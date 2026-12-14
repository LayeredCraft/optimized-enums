using System.Text.Json;
using System.Text.Json.Serialization;
using LayeredCraft.OptimizedEnums;
using LayeredCraft.OptimizedEnums.SystemTextJson;

var h = JsonSerializer.Deserialize("""{"S":"Paid"}""", Ctx.Default.Holder)!;
Console.WriteLine(h.S == Status.Paid ? "GATE-OK read" : "GATE-FAIL read");
Console.WriteLine(JsonSerializer.Serialize(h, Ctx.Default.Holder));

public sealed record Holder(Status S);

[JsonSerializable(typeof(Holder))]
public sealed partial class Ctx : JsonSerializerContext;

[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByName)]
public sealed partial class Status : OptimizedEnum<Status, int>
{
    public static readonly Status Paid = new(2, nameof(Paid));
    private Status(int v, string n) : base(v, n) { }
}
