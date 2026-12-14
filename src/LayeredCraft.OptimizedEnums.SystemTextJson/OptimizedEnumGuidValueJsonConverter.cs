using System.Text.Json;
using System.Text.Json.Serialization;

namespace LayeredCraft.OptimizedEnums.SystemTextJson;

/// <summary>Strict converter that reads and writes a Guid-valued enum as a JSON string.</summary>
public sealed class OptimizedEnumGuidValueJsonConverter<TEnum> : JsonConverter<TEnum>
    where TEnum : OptimizedEnum<TEnum, Guid>, IOptimizedEnumLookup<TEnum, Guid>
{
    /// <inheritdoc />
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException($"Expected JSON String for {typeof(TEnum).Name} but found {reader.TokenType}.");

        if (!reader.TryGetGuid(out var value))
            throw new JsonException($"The JSON string is not a valid Guid for {typeof(TEnum).Name}.");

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
