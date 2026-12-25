using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Channels;
using DotAndGame.Shared;

namespace DotAndGame.Server;

internal sealed class ClientHandler(TcpClient client, TcpGameServer server)
{
    private readonly Channel<GameMessage> _outgoing = Channel.CreateBounded<GameMessage>(256);

    internal void Enqueue(GameMessage message)
    {
        // Если клиент перестал читать, завершаем его очередь без потери
        // событий у остальных участников.
        if (!_outgoing.Writer.TryWrite(message))
            _outgoing.Writer.TryComplete();
    }

    internal async Task RunAsync()
    {
        Player? player = null;
        try
        {
            using var stream = client.GetStream();
            using var reader = new StreamReader(stream);
            using var writer = new StreamWriter(stream) { AutoFlush = true };

            string? firstLine = await reader.ReadLineAsync();
            if (firstLine is null)
                return;

            var join = GameMessage.Parse(firstLine);
            if (join.Type != "Join" || string.IsNullOrWhiteSpace(join.Name))
            {
                await SendErrorAsync(writer, "Для входа укажите имя игрока.");
                return;
            }

            player = server.Join(this, join.Name.Trim());
            if (player is null)
            {
                await SendErrorAsync(writer, "Все шесть цветов заняты. Дождитесь выхода одного из игроков.");
                return;
            }

            Console.WriteLine($"{player.Name} подключился ({player.Color}).");
            using var stop = new CancellationTokenSource();
            var receiving = ReceiveAsync(reader, player.Id, stop.Token);
            var sending = SendAsync(writer, stop.Token);
            await Task.WhenAny(receiving, sending);
            stop.Cancel();
            await Task.WhenAll(receiving, sending);
        }
        catch (OperationCanceledException)
        {
            // Второй цикл завершён после остановки первого.
        }
        catch (Exception ex) when (ex is IOException or SocketException or JsonException)
        {
            Console.WriteLine($"Соединение прервано: {ex.Message}");
        }
        finally
        {
            if (player is not null)
            {
                server.Leave(player.Id);
                Console.WriteLine($"{player.Name} отключился.");
            }
            client.Dispose();
        }
    }

    private async Task ReceiveAsync(StreamReader reader, string playerId, CancellationToken token)
    {
        while (await reader.ReadLineAsync(token) is { } line)
        {
            var message = GameMessage.Parse(line);
            if (message is { Type: "PlacePoint", X: float x, Y: float y })
                server.PlacePoint(playerId, x, y);
        }
    }

    private async Task SendAsync(StreamWriter writer, CancellationToken token)
    {
        await foreach (var message in _outgoing.Reader.ReadAllAsync(token))
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            await writer.WriteLineAsync(message.ToJson().AsMemory(), timeout.Token);
        }
    }

    private static Task SendErrorAsync(StreamWriter writer, string error) =>
        writer.WriteLineAsync(new GameMessage { Type = "Error", Error = error }.ToJson());
}
