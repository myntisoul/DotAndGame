using DotAndGame.Shared;

namespace DotAndGame.Server;

public sealed class GameState
{
    private static readonly string[] Palette =
        ["#E74C3C", "#3498DB", "#2ECC71", "#9B59B6", "#F39C12", "#1ABC9C"];

    private readonly Dictionary<string, Player> _players = new();
    private readonly List<GamePoint> _points = new();

    public Player[] GetPlayers() => _players.Values.ToArray();
    public GamePoint[] GetPoints() => _points.ToArray();

    public Player? TryJoin(string name)
    {
        string? color = Palette.FirstOrDefault(candidate =>
            !_players.Values.Any(player => player.Color == candidate));

        if (color is null)
            return null;

        var player = new Player(Guid.NewGuid().ToString(), name, color);
        _players.Add(player.Id, player);
        return player;
    }

    public GamePoint? PlacePoint(string playerId, float x, float y)
    {
        if (!_players.TryGetValue(playerId, out var owner) ||
            !float.IsFinite(x) || !float.IsFinite(y) ||
            x < 0 || x > 1 || y < 0 || y > 1)
            return null;

        // Сохраняем цвет на момент хода, даже если игрок позже выйдет.
        var point = new GamePoint(x, y, owner.Id, owner.Color);
        _points.Add(point);
        return point;
    }

    public void Leave(string playerId)
    {
        if (_players.Remove(playerId) && _players.Count == 0)
            _points.Clear();
    }
}
