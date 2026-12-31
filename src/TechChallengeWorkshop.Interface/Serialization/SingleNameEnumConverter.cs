using System.Text.Json;
using System.Text.Json.Serialization;

namespace TechChallengeWorkshop.Interface.Serialization;

public sealed class SingleNameEnumConverter<TEnum> : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
        var name = Enum.GetNames<TEnum>()
            .SingleOrDefault(name => name.Equals(text, StringComparison.OrdinalIgnoreCase));

        return name is null ? throw new JsonException() : Enum.Parse<TEnum>(name);
    }

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
