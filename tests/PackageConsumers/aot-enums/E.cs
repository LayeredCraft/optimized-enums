using System.Text.Json.Serialization;
using LayeredCraft.OptimizedEnums;
using LayeredCraft.OptimizedEnums.SystemTextJson;
namespace Enums;
[JsonConverter(typeof(OptimizedEnumStringValueJsonConverter<RemoteAlignment>))]
public sealed partial class RemoteAlignment : OptimizedEnum<RemoteAlignment, string>
{
    public static readonly RemoteAlignment Jedi = new("jedi", nameof(Jedi));
    public static readonly RemoteAlignment Sith = new("sith", nameof(Sith));
    private RemoteAlignment(string v, string n) : base(v, n) { }
}
[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByValue)]
public sealed partial class GenRank : OptimizedEnum<GenRank, int>
{
    public static readonly GenRank One = new(1, nameof(One));
    private GenRank(int v, string n) : base(v, n) { }
}

public static class Probe
{
    public static bool GeneratedByValueRoundTrip()
    {
        var c = new OptimizedEnumInt32ValueJsonConverter<GenRank>();
        var r = new System.Text.Json.Utf8JsonReader("1"u8); r.Read();
        var ok = c.Read(ref r, typeof(GenRank), new System.Text.Json.JsonSerializerOptions()) == GenRank.One;
        var r2 = new System.Text.Json.Utf8JsonReader("\"1\""u8); r2.Read();
        try { c.Read(ref r2, typeof(GenRank), new System.Text.Json.JsonSerializerOptions()); return false; }
        catch (System.Text.Json.JsonException) { return ok; }
    }
}
