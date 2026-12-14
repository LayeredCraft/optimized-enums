using System.Text.Json;
using System.Text.Json.Serialization;

namespace LayeredCraft.OptimizedEnums.SystemTextJson;

/// <summary>Strict converter that reads and writes an enum as its member name (exact, case-sensitive), for any value type.</summary>
public sealed class OptimizedEnumNameJsonConverter<TEnum, TValue> : JsonConverter<TEnum>
    where TEnum : OptimizedEnum<TEnum, TValue>, IOptimizedEnumLookup<TEnum, TValue>
    where TValue : notnull, IComparable<TValue>
{
    /// <inheritdoc />
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException($"Expected JSON String for {typeof(TEnum).Name} but found {reader.TokenType}.");

        var name = reader.GetString()!;
        if (!TEnum.TryFromName(name, out var result))
            throw new JsonException($"'{name}' is not a valid name for {typeof(TEnum).Name}.");

        return result;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteStringValue(value.Name);
    }
}
