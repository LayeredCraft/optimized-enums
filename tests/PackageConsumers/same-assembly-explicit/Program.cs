using System.Text.Json;
using System.Text.Json.Serialization;
using LayeredCraft.OptimizedEnums;
using LayeredCraft.OptimizedEnums.SystemTextJson;

// Option A: a same-assembly JsonSerializerContext needs the converter written in source.
var h = JsonSerializer.Deserialize("""{"S":"Paid"}""", Ctx.Default.Holder)!;
Console.WriteLine(h.S == Status.Paid ? "EXPLICIT-OK read" : "EXPLICIT-FAIL read");
Console.WriteLine(JsonSerializer.Serialize(h, Ctx.Default.Holder));

public sealed record Holder(Status S);

[JsonSerializable(typeof(Holder))]
public sealed partial class Ctx : JsonSerializerContext;

[JsonConverter(typeof(OptimizedEnumNameJsonConverter<Status, int>))]
[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByName)]
public sealed partial class Status : OptimizedEnum<Status, int>
{
    public static readonly Status Paid = new(2, nameof(Paid));
    private Status(int v, string n) : base(v, n) { }
}
