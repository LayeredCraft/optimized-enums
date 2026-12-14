using LayeredCraft.OptimizedEnums;
using LayeredCraft.OptimizedEnums.SystemTextJson;
namespace Legacy;
[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByValue)]
public sealed partial class Rank : OptimizedEnum<Rank, int>
{
    public static readonly Rank One = new(1, nameof(One));
    public static readonly Rank Two = new(2, nameof(Two));
    private Rank(int v, string n) : base(v, n) { }
}
[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByName)]
public sealed partial class Side : OptimizedEnum<Side, string>
{
    public static readonly Side Light = new("light", nameof(Light));
    private Side(string v, string n) : base(v, n) { }
}
public static class Api
{
    public static string Run()
    {
        var o = System.Text.Json.JsonSerializer.Serialize(new Holder { R = Rank.Two, S = Side.Light });
        var h = System.Text.Json.JsonSerializer.Deserialize<Holder>(o)!;
        var iface = typeof(Rank).GetInterfaces().Any(i => i.Name.StartsWith("IOptimizedEnumLookup"));
        return $"{o} roundtrip={h.R == Rank.Two && h.S == Side.Light} lookupInterface={iface} coreAsm={typeof(OptimizedEnum<,>).Assembly.GetName().Version}";
    }
}
public sealed class Holder { public Rank R { get; set; } = Rank.One; public Side S { get; set; } = Side.Light; }
