using LayeredCraft.OptimizedEnums.SystemTextJson.Generator.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace LayeredCraft.OptimizedEnums.SystemTextJson.Tests;

public class StampedConverterContextAnalyzerTests
{
    private const string Enum = """
        using LayeredCraft.OptimizedEnums;
        using LayeredCraft.OptimizedEnums.SystemTextJson;
        using System.Text.Json.Serialization;

        namespace MyApp;

        [OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByValue)]
        public sealed partial class Color : OptimizedEnum<Color, int>
        {
            public static readonly Color Red = new(1, nameof(Red));
            private Color(int value, string name) : base(value, name) { }
        }

        [OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByName)]
        public sealed partial class Shape : OptimizedEnum<Shape, int>
        {
            public static readonly Shape Round = new(1, nameof(Round));
            private Shape(int value, string name) : base(value, name) { }
        }

        public sealed class Paint { public Color Color { get; set; } = Color.Red; }
        public sealed class Other { public Shape Shape { get; set; } = Shape.Round; }
        """;

    private static async Task<IReadOnlyList<Diagnostic>> Analyze(string source)
    {
        var ct = TestContext.Current.CancellationToken;
        var (driver, compilation) = GeneratorTestHelpers.GenerateFromSource(
            new VerifyTestOptions { SourceCode = source }, ct);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var withGenerated, out _, ct);
        var result = await withGenerated
            .WithAnalyzers([new StampedConverterContextAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(ct);
        return result.Where(d => d.Id == "OE2005").ToList();
    }

    [Fact]
    public async Task Warns_for_enum_reachable_through_property_of_serializable_type()
    {
        var diagnostics = await Analyze(Enum + """

            [JsonSerializable(typeof(Paint))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        var d = diagnostics.Should().ContainSingle().Subject;
        d.Severity.Should().Be(DiagnosticSeverity.Warning);
        var message = d.GetMessage();
        message.Should().Contain("Color").And.Contain("AppContext")
            .And.Contain("OptimizedEnumInt32ValueJsonConverter<Color>");
    }

    [Fact]
    public async Task Warns_for_enum_serialized_directly_and_names_the_name_converter()
    {
        var diagnostics = await Analyze(Enum + """

            [JsonSerializable(typeof(Shape))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().ContainSingle().Which.GetMessage()
            .Should().Contain("OptimizedEnumNameJsonConverter<Shape, int>");
    }

    [Fact]
    public async Task Warns_for_enum_inside_collection()
    {
        var diagnostics = await Analyze(Enum + """

            [JsonSerializable(typeof(System.Collections.Generic.List<Color>))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().ContainSingle().Which.GetMessage().Should().Contain("Color");
    }

    [Fact]
    public async Task Does_not_warn_for_enum_unrelated_to_the_context()
    {
        var diagnostics = await Analyze(Enum + """

            [JsonSerializable(typeof(Paint))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().NotContain(d => d.GetMessage().Contains("'Shape'"));
    }

    [Fact]
    public async Task Does_not_warn_without_a_serializer_context()
    {
        (await Analyze(Enum)).Should().BeEmpty();
    }

    [Fact]
    public async Task Does_not_warn_when_enum_has_explicit_JsonConverter()
    {
        var source = (Enum + """

            [JsonSerializable(typeof(Paint))]
            public partial class AppContext : JsonSerializerContext { }
            """).Replace(
                "[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByValue)]",
                "[JsonConverter(typeof(OptimizedEnumInt32ValueJsonConverter<Color>))]\n[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByValue)]");

        (await Analyze(source)).Should().BeEmpty();
    }

    [Fact]
    public async Task Does_not_warn_when_context_registers_the_converter_in_options()
    {
        var diagnostics = await Analyze(Enum + """

            [JsonSourceGenerationOptions(Converters = [typeof(OptimizedEnumInt32ValueJsonConverter<Color>)])]
            [JsonSerializable(typeof(Paint))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Does_not_warn_when_member_has_explicit_JsonConverter()
    {
        var source = (Enum + """

            [JsonSerializable(typeof(Paint))]
            public partial class AppContext : JsonSerializerContext { }
            """).Replace(
                "public sealed class Paint { public Color",
                "public sealed class Paint { [JsonConverter(typeof(OptimizedEnumInt32ValueJsonConverter<Color>))] public Color");

        (await Analyze(source)).Should().BeEmpty();
    }

    [Fact]
    public async Task Does_not_warn_for_JsonIgnore_member()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class Ignored { [JsonIgnore] public Color? Color { get; set; } }

            [JsonSerializable(typeof(Ignored))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Still_warns_for_JsonIgnore_with_a_condition_other_than_Always()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class Conditional { [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Color? Color { get; set; } }

            [JsonSerializable(typeof(Conditional))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().ContainSingle();
    }

    [Fact]
    public async Task Suggested_converter_for_nullable_property_names_the_non_nullable_enum()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class Nullable { public Shape? Shape { get; set; } public Color? Color { get; set; } }

            [JsonSerializable(typeof(Nullable))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        var messages = diagnostics.Select(d => d.GetMessage()).ToList();
        messages.Should().HaveCount(2);
        messages.Should().OnlyContain(m => !m.Contains("?"));
    }

    [Fact]
    public async Task Does_not_warn_for_public_field_when_fields_are_not_included()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class FieldHolder { public Color Color = Color.Red; }

            [JsonSerializable(typeof(FieldHolder))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Warns_for_public_field_with_JsonInclude()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class FieldHolder { [JsonInclude] public Color Color = Color.Red; }

            [JsonSerializable(typeof(FieldHolder))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().ContainSingle();
    }

    [Fact]
    public async Task Warns_for_public_field_when_context_sets_IncludeFields()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class FieldHolder { public Color Color = Color.Red; }

            [JsonSourceGenerationOptions(IncludeFields = true)]
            [JsonSerializable(typeof(FieldHolder))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().ContainSingle();
    }

    [Fact]
    public async Task Does_not_traverse_type_with_its_own_JsonConverter()
    {
        var diagnostics = await Analyze(Enum + """

            [JsonConverter(typeof(DtoConverter))]
            public sealed class CustomDto { public Color Color { get; set; } = Color.Red; }

            public sealed class DtoConverter : JsonConverter<CustomDto>
            {
                public override CustomDto Read(ref System.Text.Json.Utf8JsonReader reader, System.Type t, System.Text.Json.JsonSerializerOptions o) => new();
                public override void Write(System.Text.Json.Utf8JsonWriter w, CustomDto v, System.Text.Json.JsonSerializerOptions o) { }
            }

            [JsonSerializable(typeof(CustomDto))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Does_not_warn_for_generic_argument_unused_by_the_contract()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class Envelope<T> { public string Name { get; set; } = ""; [JsonIgnore] public T? Ignored { get; set; } }

            [JsonSerializable(typeof(Envelope<Color>))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Warns_for_generic_argument_used_by_a_member_of_the_contract()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class Envelope<T> { public T? Payload { get; set; } }

            [JsonSerializable(typeof(Envelope<Color>))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().ContainSingle();
    }

    [Fact]
    public async Task Warns_for_enum_inside_dictionary_value()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class Maps { public System.Collections.Generic.Dictionary<string, Shape> Shapes { get; set; } = new(); }

            [JsonSerializable(typeof(Maps))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().ContainSingle().Which.GetMessage().Should().Contain("Shape");
    }

    [Fact]
    public async Task Does_not_warn_when_a_non_generic_converter_for_the_enum_is_registered_on_the_context()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class ColorConverter : JsonConverter<Color>
            {
                public override Color Read(ref System.Text.Json.Utf8JsonReader reader, System.Type t, System.Text.Json.JsonSerializerOptions o) => Color.Red;
                public override void Write(System.Text.Json.Utf8JsonWriter w, Color v, System.Text.Json.JsonSerializerOptions o) { }
            }

            [JsonSourceGenerationOptions(Converters = [typeof(ColorConverter)])]
            [JsonSerializable(typeof(Paint))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Does_not_traverse_dto_covered_by_a_converter_registered_on_the_context()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class PaintConverter : JsonConverter<Paint>
            {
                public override Paint Read(ref System.Text.Json.Utf8JsonReader reader, System.Type t, System.Text.Json.JsonSerializerOptions o) => new();
                public override void Write(System.Text.Json.Utf8JsonWriter w, Paint v, System.Text.Json.JsonSerializerOptions o) { }
            }

            [JsonSourceGenerationOptions(Converters = [typeof(PaintConverter)])]
            [JsonSerializable(typeof(Paint))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Does_not_traverse_collection_covered_by_a_converter_registered_on_the_context()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class ColorsConverter : JsonConverter<System.Collections.Generic.List<Color>>
            {
                public override System.Collections.Generic.List<Color> Read(ref System.Text.Json.Utf8JsonReader reader, System.Type t, System.Text.Json.JsonSerializerOptions o) => new();
                public override void Write(System.Text.Json.Utf8JsonWriter w, System.Collections.Generic.List<Color> v, System.Text.Json.JsonSerializerOptions o) { }
            }

            [JsonSourceGenerationOptions(Converters = [typeof(ColorsConverter)])]
            [JsonSerializable(typeof(System.Collections.Generic.List<Color>))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Does_not_warn_for_indexer()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class Indexed { public Color this[int index] => Color.Red; }

            [JsonSerializable(typeof(Indexed))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Warns_when_registered_converter_only_mentions_the_enum_as_a_generic_argument_of_another_type()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class ListConverter<T> : JsonConverter<System.Collections.Generic.List<T>>
            {
                public override System.Collections.Generic.List<T> Read(ref System.Text.Json.Utf8JsonReader reader, System.Type t, System.Text.Json.JsonSerializerOptions o) => new();
                public override void Write(System.Text.Json.Utf8JsonWriter w, System.Collections.Generic.List<T> v, System.Text.Json.JsonSerializerOptions o) { }
            }

            [JsonSourceGenerationOptions(Converters = [typeof(ListConverter<Color>)])]
            [JsonSerializable(typeof(Paint))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().ContainSingle().Which.GetMessage().Should().Contain("Color");
    }

    [Fact]
    public async Task Warns_for_element_of_non_generic_collection_type()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class Colors : System.Collections.Generic.List<Color> { }

            [JsonSerializable(typeof(Colors))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().ContainSingle().Which.GetMessage().Should().Contain("Color");
    }

    [Fact]
    public async Task Warns_for_enum_in_IEnumerable_interface_type()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class Holder { public System.Collections.Generic.IEnumerable<Color> Colors { get; set; } = []; }

            [JsonSerializable(typeof(Holder))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().ContainSingle().Which.GetMessage().Should().Contain("Color");
    }

    [Fact]
    public async Task Does_not_traverse_key_value_pair_covered_by_a_registered_converter()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class PairConverter : JsonConverter<System.Collections.Generic.KeyValuePair<string, Color>>
            {
                public override System.Collections.Generic.KeyValuePair<string, Color> Read(ref System.Text.Json.Utf8JsonReader reader, System.Type t, System.Text.Json.JsonSerializerOptions o) => default;
                public override void Write(System.Text.Json.Utf8JsonWriter w, System.Collections.Generic.KeyValuePair<string, Color> v, System.Text.Json.JsonSerializerOptions o) { }
            }

            [JsonSourceGenerationOptions(Converters = [typeof(PairConverter)])]
            [JsonSerializable(typeof(System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, Color>>))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Does_not_walk_members_of_a_collection_type()
    {
        var diagnostics = await Analyze(Enum + """

            public sealed class Numbers : System.Collections.Generic.List<int> { public Color Color { get; set; } = Color.Red; }

            [JsonSerializable(typeof(Numbers))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Stays_silent_for_dictionary_when_a_key_value_pair_converter_is_registered()
    {
        // Intentionally conservative: the interaction between a pair converter and the dictionary contract is not modelled.
        var diagnostics = await Analyze(Enum + """

            public sealed class PairConverter : JsonConverter<System.Collections.Generic.KeyValuePair<string, Color>>
            {
                public override System.Collections.Generic.KeyValuePair<string, Color> Read(ref System.Text.Json.Utf8JsonReader reader, System.Type t, System.Text.Json.JsonSerializerOptions o) => default;
                public override void Write(System.Text.Json.Utf8JsonWriter w, System.Collections.Generic.KeyValuePair<string, Color> v, System.Text.Json.JsonSerializerOptions o) { }
            }

            [JsonSourceGenerationOptions(Converters = [typeof(PairConverter)])]
            [JsonSerializable(typeof(System.Collections.Generic.Dictionary<string, Color>))]
            public partial class AppContext : JsonSerializerContext { }
            """);

        diagnostics.Should().BeEmpty();
    }
}
