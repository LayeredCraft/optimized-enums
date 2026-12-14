using System.Text.Json;
using System.Text.Json.Serialization;
using LayeredCraft.OptimizedEnums.SystemTextJson.Runtime.Fixtures;

namespace LayeredCraft.OptimizedEnums.SystemTextJson.Runtime.Tests;

[JsonConverter(typeof(OptimizedEnumStringValueJsonConverter<Alignment>))]
public sealed partial class Alignment : OptimizedEnum<Alignment, string>
{
    public static readonly Alignment Jedi = new("jedi", nameof(Jedi));
    public static readonly Alignment GrayJedi = new("gray_jedi", nameof(GrayJedi));
    private Alignment(string value, string name) : base(value, name) { }
}

[JsonConverter(typeof(OptimizedEnumInt32ValueJsonConverter<Level>))]
public sealed partial class Level : OptimizedEnum<Level, int>
{
    public static readonly Level Low = new(1, nameof(Low));
    public static readonly Level High = new(3, nameof(High));
    private Level(int value, string name) : base(value, name) { }
}

[JsonConverter(typeof(OptimizedEnumInt64ValueJsonConverter<Big>))]
public sealed partial class Big : OptimizedEnum<Big, long>
{
    public static readonly Big Small = new(1L, nameof(Small));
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
    public static readonly Color Red = new(1, nameof(Red));
    public static readonly Color Blue = new(2, nameof(Blue));
    private Color(int value, string name) : base(value, name) { }
}

public sealed record Holder(Alignment A, Level L, Big B, Tag T, Color C, RemoteAlignment RA, RemoteRank RR);

// Same-assembly context: the enums above and this context are compiled together, which is exactly the case where the
// generated [JsonConverter] stamp is invisible to System.Text.Json's generator. Explicit attributes make it work.
[JsonSerializable(typeof(Holder))]
internal sealed partial class HolderContext : JsonSerializerContext;

public class ConverterTests
{
    private const string Json =
        """{"A":"gray_jedi","L":3,"B":9000000000,"T":"11111111-1111-1111-1111-111111111111","C":"Blue","RA":"sith","RR":2}""";

    private static Holder Sample() => new(Alignment.GrayJedi, Level.High, Big.Huge, Tag.One, Color.Blue, RemoteAlignment.Sith, RemoteRank.Knight);

    [Fact]
    public void ASameAssemblyAndCrossAssemblyContextWritesTheStableValues()
    {
        JsonSerializer.Serialize(Sample(), HolderContext.Default.Holder).Should().Be(Json);
    }

    [Fact]
    public void AContextReadsEveryEnumBackToTheSameMember()
    {
        var holder = JsonSerializer.Deserialize(Json, HolderContext.Default.Holder)!;

        holder.A.Should().BeSameAs(Alignment.GrayJedi);
        holder.L.Should().BeSameAs(Level.High);
        holder.B.Should().BeSameAs(Big.Huge);
        holder.T.Should().BeSameAs(Tag.One);
        holder.C.Should().BeSameAs(Color.Blue);
        holder.RA.Should().BeSameAs(RemoteAlignment.Sith);
        holder.RR.Should().BeSameAs(RemoteRank.Knight);
    }

    [Fact]
    public void PlainJsonSerializerWithoutAContextBehavesTheSame()
    {
        JsonSerializer.Serialize(Sample()).Should().Be(Json);
        JsonSerializer.Deserialize<Holder>(Json)!.A.Should().BeSameAs(Alignment.GrayJedi);
    }

    public static TheoryData<Type, string> Rejected() =>
    [
        (typeof(Alignment), "1"),
        (typeof(Alignment), "true"),
        (typeof(Alignment), "\"Jedi\""),
        (typeof(Alignment), "\"JEDI\""),
        (typeof(Alignment), "\"GrayJedi\""),
        (typeof(Alignment), "\"padawan\""),
        (typeof(Alignment), "{}"),
        (typeof(Level), "\"1\""),
        (typeof(Level), "1.5"),
        (typeof(Level), "2"),
        (typeof(Level), "3000000000"),
        (typeof(Level), "null"),
        (typeof(Big), "\"1\""),
        (typeof(Big), "1.0"),
        (typeof(Big), "2"),
        (typeof(Tag), "\"not-a-guid\""),
        (typeof(Tag), "\"22222222-2222-2222-2222-222222222222\""),
        (typeof(Tag), "5"),
        (typeof(Color), "1"),
        (typeof(Color), "\"red\""),
        (typeof(Color), "\"Green\""),
    ];

    [Theory]
    [MemberData(nameof(Rejected))]
    public void StrictReadingRejectsWrongTokensWrongCaseAndUnknownValues(Type type, string json)
    {
        var read = () => JsonSerializer.Deserialize(json, type);

        if (json == "null" && !type.IsValueType)
        {
            read().Should().BeNull("System.Text.Json never calls a converter for JSON null on a reference type");
            return;
        }

        read.Should().Throw<JsonException>();
    }
}
