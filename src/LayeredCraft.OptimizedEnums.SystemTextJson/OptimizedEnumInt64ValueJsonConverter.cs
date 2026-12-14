using System.Text.Json;
using System.Text.Json.Serialization;

namespace LayeredCraft.OptimizedEnums.SystemTextJson;

/// <summary>Strict converter that reads and writes a long-valued enum as a JSON integer.</summary>
public sealed class OptimizedEnumInt64ValueJsonConverter<TEnum> : JsonConverter<TEnum>
    where TEnum : OptimizedEnum<TEnum, long>, IOptimizedEnumLookup<TEnum, long>
{
    /// <inheritdoc />
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.Number)
            throw new JsonException($"Expected JSON Number for {typeof(TEnum).Name} but found {reader.TokenType}.");

        if (!reader.TryGetInt64(out var value))
            throw new JsonException($"The JSON number is not a valid Int64 for {typeof(TEnum).Name}.");

        if (!TEnum.TryFromValue(value, out var result))
            throw new JsonException($"'{value}' is not a valid value for {typeof(TEnum).Name}.");

        return result;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteNumberValue(value.Value);
    }
}
