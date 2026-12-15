using System.Text.Json;
using System.Text.Json.Serialization;

namespace Endure.Domain.Modules.Xp.Entities;

[JsonConverter(typeof(StatKeyJsonConverter))]
public readonly record struct StatKey(string Value)
{
    public static readonly StatKey End = new StatKey("End");
    public static readonly StatKey Str = new StatKey("Str");
    public static readonly StatKey Con = new StatKey("Con");
    public static readonly StatKey Wis = new StatKey("Wis");

    public override string ToString()
    {
        return Value;
    }
}

public sealed class StatKeyJsonConverter : JsonConverter<StatKey>
{
    public override StatKey Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var statKey = new StatKey(reader.GetString()!);
        return statKey;
    }

    public override void Write(Utf8JsonWriter writer, StatKey value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.Value);
    }
}
