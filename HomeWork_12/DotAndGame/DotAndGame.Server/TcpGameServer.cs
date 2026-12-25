using System.Net;
using System.Net.Sockets;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public sealed class TcpGameServer
{
    private readonly object _sync = new();
    private readonly GameState _state = new();
    private readonly Dictionary<string, ClientHandler> _clients = new();

    public async Task RunAsync(int port)
    {
        using var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        Console.WriteLine($"Сервер запущен на порту {port}.");

        while (true)
        {
            var client = await listener.AcceptTcpClientAsync();
            _ = new ClientHandler(client, this).RunAsync();
        }
    }

    // Под общей блокировкой меняем состояние и ставим события в очередь.
    // У каждого клиента своя задача записи в сеть.
    internal Player? Join(ClientHandler client, string name)
    {
        lock (_sync)
        {
            var player = _state.TryJoin(name);
            if (player is null)
                return null;

            var players = _state.GetPlayers();
            client.Enqueue(new GameMessage
            {
                Type = "GameState",
                PlayerId = player.Id,
                Players = players,
                Points = _state.GetPoints()
            });
            Broadcast(new GameMessage { Type = "Players", Players = players });
            _clients.Add(player.Id, client);
            return player;
        }
    }

    internal void PlacePoint(string playerId, float x, float y)
    {
        lock (_sync)
        {
            var point = _state.PlacePoint(playerId, x, y);
            if (point is null)
                return;

            Broadcast(new GameMessage
            {
                Type = "PointAdded",
                PlayerId = point.PlayerId,
                Color = point.Color,
                X = point.X,
                Y = point.Y
            });
        }
    }

    internal void Leave(string playerId)
    {
        lock (_sync)
        {
            _clients.Remove(playerId);
            _state.Leave(playerId);
            Broadcast(new GameMessage { Type = "Players", Players = _state.GetPlayers() });
        }
    }

    private void Broadcast(GameMessage message)
    {
        foreach (var client in _clients.Values)
            client.Enqueue(message);
    }
}
