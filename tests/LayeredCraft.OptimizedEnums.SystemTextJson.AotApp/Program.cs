using System.Text.Json;
using System.Text.Json.Serialization;
using LayeredCraft.OptimizedEnums;
using LayeredCraft.OptimizedEnums.SystemTextJson;
using LayeredCraft.OptimizedEnums.SystemTextJson.Runtime.Fixtures;

var json = """{"A":"gray_jedi","L":3,"B":9000000000,"T":"11111111-1111-1111-1111-111111111111","C":"Blue","RA":"sith","RR":2}""";
var holder = JsonSerializer.Deserialize(json, AotContext.Default.Holder)
    ?? throw new InvalidOperationException("null holder");
var back = JsonSerializer.Serialize(holder, AotContext.Default.Holder);
if (back != json) throw new InvalidOperationException($"roundtrip mismatch: {back}");

foreach (var bad in new[] { """{"A":"JEDI"}""", """{"L":2}""", """{"RA":"x"}""", """{"C":"red"}""" })
{
    try { JsonSerializer.Deserialize(bad, AotContext.Default.Holder); throw new InvalidOperationException($"accepted {bad}"); }
    catch (JsonException) { }
}
// Generated (existing [OptimizedEnumJsonConverter]) ByValue converters under NativeAOT, plain converter call (no context).
var opts = new JsonSerializerOptions();
var gs = (System.Text.Json.Serialization.JsonConverter<GenString>)new GenStringValueJsonConverter();
var gi = (System.Text.Json.Serialization.JsonConverter<GenInt>)new GenIntValueJsonConverter();
var r = new Utf8JsonReader("\"x\""u8); r.Read();
if (gs.Read(ref r, typeof(GenString), opts) != GenString.X) throw new InvalidOperationException("gen string");
var r2 = new Utf8JsonReader("7"u8); r2.Read();
if (gi.Read(ref r2, typeof(GenInt), opts) != GenInt.Seven) throw new InvalidOperationException("gen int");
Console.WriteLine("AOT-OK");

[JsonConverter(typeof(OptimizedEnumStringValueJsonConverter<Alignment>))]
public sealed partial class Alignment : OptimizedEnum<Alignment, string>
{
    public static readonly Alignment GrayJedi = new("gray_jedi", nameof(GrayJedi));
    private Alignment(string value, string name) : base(value, name) { }
}

[JsonConverter(typeof(OptimizedEnumInt32ValueJsonConverter<Level>))]
public sealed partial class Level : OptimizedEnum<Level, int>
{
    public static readonly Level High = new(3, nameof(High));
    private Level(int value, string name) : base(value, name) { }
}

[JsonConverter(typeof(OptimizedEnumInt64ValueJsonConverter<Big>))]
public sealed partial class Big : OptimizedEnum<Big, long>
{
    public static readonly Big Huge = new(9_000_000_000L, nameof(Huge));
    private Big(long value, string name) : base(value, name) { }
}

[JsonConverter(typeof(OptimizedEnumGuidValueJsonConverter<Tag>))]
public sealed partial class Tag : OptimizedEnum<Tag, Guid>
{
    public static readonly Tag One = new(Guid.Parse("11111111-1111-1111-1111-111111111111"), nameof(One));
    private Tag(Guid value, string name) : base(value, name) { }
}

[JsonConverter(typeof(OptimizedEnumNameJsonConverter<Color, int>))]
public sealed partial class Color : OptimizedEnum<Color, int>
{
    public static readonly Color Blue = new(2, nameof(Blue));
    private Color(int value, string name) : base(value, name) { }
}

public sealed record Holder(Alignment A, Level L, Big B, Tag T, Color C, RemoteAlignment RA, RemoteRank RR);

[JsonSerializable(typeof(Holder))]
internal sealed partial class AotContext : JsonSerializerContext;

[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByValue)]
public sealed partial class GenString : OptimizedEnum<GenString, string>
{
    public static readonly GenString X = new("x", nameof(X));
    private GenString(string value, string name) : base(value, name) { }
}

[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByValue)]
public sealed partial class GenInt : OptimizedEnum<GenInt, int>
{
    public static readonly GenInt Seven = new(7, nameof(Seven));
    private GenInt(int value, string name) : base(value, name) { }
}
