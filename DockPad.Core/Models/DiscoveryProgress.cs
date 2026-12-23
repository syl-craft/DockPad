using System.Text.Json;
using System.Text.Json.Serialization;

namespace DockPad.Models;

/// <summary>Progression persistante ; les identifiants restent stables entre versions et langues.</summary>
[JsonConverter(typeof(DiscoveryProgressConverter))]
public sealed class DiscoveryProgress
{
    public bool Collapsed { get; set; }
    public bool Dismissed { get; set; }
    public HashSet<string> Completed { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public static bool IsStep(string id) => id.Length is 2 or 3 && id[0] == 'O' && int.TryParse(id[1..], out var n) && n is >= 1 and <= 12 && id == $"O{n}";
    public bool Complete(string id) => IsStep(id) && Completed.Add(id);
    public bool Uncomplete(string id) => Completed.Remove(id);
    public static IReadOnlyList<string> VisibleSteps(bool ai, bool claude) => Enumerable.Range(1, claude && ai ? 12 : ai ? 11 : 10).Select(n => $"O{n}").ToArray();
    public int Count(IEnumerable<string> visible) => visible.Count(Completed.Contains);
}

/// <summary>Une section nulle, inconnue ou abîmée ne fait pas perdre les autres réglages.</summary>
public sealed class DiscoveryProgressConverter : JsonConverter<DiscoveryProgress>
{
    public override bool HandleNull => true;
    public override DiscoveryProgress Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var result = new DiscoveryProgress();
        if (document.RootElement.ValueKind != JsonValueKind.Object) return result;
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (property.Name.Equals("collapsed", StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False) result.Collapsed = property.Value.GetBoolean();
            if (property.Name.Equals("dismissed", StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False) result.Dismissed = property.Value.GetBoolean();
            if (property.Name.Equals("completed", StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind == JsonValueKind.Array)
                foreach (var item in property.Value.EnumerateArray())
                    if (item.ValueKind == JsonValueKind.String && item.GetString() is { } id && DiscoveryProgress.IsStep(id.ToUpperInvariant())) result.Complete(id.ToUpperInvariant());
        }
        return result;
    }
    public override void Write(Utf8JsonWriter writer, DiscoveryProgress value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteBoolean("collapsed", value.Collapsed); writer.WriteBoolean("dismissed", value.Dismissed);
        writer.WriteStartArray("completed");
        foreach (var id in value.Completed.OrderBy(x => x)) writer.WriteStringValue(id);
        writer.WriteEndArray(); writer.WriteEndObject();
    }
}
