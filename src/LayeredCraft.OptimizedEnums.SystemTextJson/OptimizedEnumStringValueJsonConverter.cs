using System.Text.Json;
using System.Text.Json.Serialization;

namespace LayeredCraft.OptimizedEnums.SystemTextJson;

/// <summary>Strict converter that reads and writes a string-valued enum as its stable string value (exact, case-sensitive).</summary>
public sealed class OptimizedEnumStringValueJsonConverter<TEnum> : JsonConverter<TEnum>
    where TEnum : OptimizedEnum<TEnum, string>, IOptimizedEnumLookup<TEnum, string>
{
    /// <inheritdoc />
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException($"Expected JSON String for {typeof(TEnum).Name} but found {reader.TokenType}.");

        var value = reader.GetString()!;

        if (!TEnum.TryFromValue(value, out var result))
            throw new JsonException($"'{value}' is not a valid value for {typeof(TEnum).Name}.");

        return result;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteStringValue(value.Value);
    }
}
