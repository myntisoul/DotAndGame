using System.Text.Json;
using System.Text.Json.Serialization;

namespace DotAndGame.Shared;

public sealed class GameMessage
{
    public required string Type { get; init; }
    public string? Name { get; init; }
    public string? PlayerId { get; init; }
    public string? Color { get; init; }
    public float? X { get; init; }
    public float? Y { get; init; }
    public Player[]? Players { get; init; }
    public GamePoint[]? Points { get; init; }
    public string? Error { get; init; }

    public string ToJson() => JsonSerializer.Serialize(this, GameJsonContext.Default.GameMessage);

    public static GameMessage Parse(string json) =>
        JsonSerializer.Deserialize(json, GameJsonContext.Default.GameMessage)
        ?? throw new JsonException("Ожидалось игровое сообщение.");
}

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(GameMessage))]
internal partial class GameJsonContext : JsonSerializerContext { }
