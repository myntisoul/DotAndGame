using System.Net.Sockets;
using System.Text;
using DotAndGame.Shared;

namespace DotAndGame.Services;

public sealed class TcpGameClient : IDisposable
{
    private readonly TcpClient _client = new();
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private StreamReader? _reader;

    public event Action<GameMessage>? MessageReceived;

    public async Task<GameMessage> ConnectAsync(string host, int port, string name)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await _client.ConnectAsync(host, port, timeout.Token);
        _reader = new StreamReader(_client.GetStream());
        await SendAsync(new GameMessage { Type = "Join", Name = name }, timeout.Token);

        var response = await ReadAsync(timeout.Token);
        if (response.Type == "Error")
            throw new InvalidOperationException(response.Error);
        if (response is not { Type: "GameState", Players: not null, Points: not null })
            throw new InvalidDataException("Сервер не прислал состояние игры.");

        return response;
    }

    public Task SendPointAsync(float x, float y) =>
        SendAsync(new GameMessage { Type = "PlacePoint", X = x, Y = y });

    private async Task SendAsync(GameMessage message, CancellationToken token = default)
    {
        byte[] line = Encoding.UTF8.GetBytes(message.ToJson() + "\n");
        await _sendLock.WaitAsync(token);
        try
        {
            await _client.GetStream().WriteAsync(line, token);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private async Task<GameMessage> ReadAsync(CancellationToken token = default)
    {
        string? line = await _reader!.ReadLineAsync(token);
        if (line is null)
            throw new EndOfStreamException("Сервер закрыл соединение.");

        return GameMessage.Parse(line);
    }

    public async Task ReceiveAsync()
    {
        while (true)
        {
            var message = await ReadAsync();
            MessageReceived?.Invoke(message);
        }
    }

    public void Dispose()
    {
        _client.Dispose();
        _reader?.Dispose();
    }
}
