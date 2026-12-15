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
    public static bool GeneratedByValueRoundTrip() =>
        System.Text.Json.JsonSerializer.Serialize(GenRank.One) == "1"
        && System.Text.Json.JsonSerializer.Deserialize<GenRank>("1") == GenRank.One;
}
