using Microsoft.CodeAnalysis;

namespace LayeredCraft.OptimizedEnums.SystemTextJson.Tests;

public class SharedConverterStampingTests
{
    private const string Shared = "global::LayeredCraft.OptimizedEnums.SystemTextJson.";

    private static string Source(string valueType, string converterType, string extraAttributes = "") => $$"""
        using LayeredCraft.OptimizedEnums;
        using LayeredCraft.OptimizedEnums.SystemTextJson;

        namespace MyApp.Domain;

        {{extraAttributes}}[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.{{converterType}})]
        public sealed partial class Thing : OptimizedEnum<Thing, {{valueType}}>
        {
            public static readonly Thing A = new("A", default({{valueType}})!);
            private Thing(string name, {{valueType}} value) : base(value, name) { }
        }
        """;

    private static (string Json, IReadOnlyList<Diagnostic> Diagnostics) Run(string source)
    {
        var (driver, _) = GeneratorTestHelpers.GenerateFromSource(
            new VerifyTestOptions { SourceCode = source },
            TestContext.Current.CancellationToken);
        var result = driver.GetRunResult();
        var json = string.Concat(result.GeneratedTrees
            .Where(t => t.FilePath.EndsWith(".SystemTextJson.g.cs", StringComparison.Ordinal))
            .Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));
        return (json, result.Diagnostics);
    }

    [Theory]
    [InlineData("string", "ByValue", "OptimizedEnumStringValueJsonConverter<global::MyApp.Domain.Thing>")]
    [InlineData("int", "ByValue", "OptimizedEnumInt32ValueJsonConverter<global::MyApp.Domain.Thing>")]
    [InlineData("long", "ByValue", "OptimizedEnumInt64ValueJsonConverter<global::MyApp.Domain.Thing>")]
    [InlineData("System.Guid", "ByValue", "OptimizedEnumGuidValueJsonConverter<global::MyApp.Domain.Thing>")]
    [InlineData("int", "ByName", "OptimizedEnumNameJsonConverter<global::MyApp.Domain.Thing, int>")]
    [InlineData("decimal", "ByName", "OptimizedEnumNameJsonConverter<global::MyApp.Domain.Thing, decimal>")]
    public void Stamps_shared_converter_and_emits_no_converter_class(string valueType, string kind, string expected)
    {
        var (json, diagnostics) = Run(Source(valueType, kind));

        json.Should().Contain($"[global::System.Text.Json.Serialization.JsonConverter(typeof({Shared}{expected}))]");
        json.Should().NotContain("sealed class");
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public void Explicit_JsonConverter_attribute_suppresses_stamping()
    {
        var (json, diagnostics) = Run(Source("int", "ByValue",
            "[System.Text.Json.Serialization.JsonConverter(typeof(OptimizedEnumInt32ValueJsonConverter<Thing>))]\n"));

        json.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public void Unsupported_value_type_by_value_emits_public_fallback_and_OE2004()
    {
        var (json, diagnostics) = Run(Source("decimal", "ByValue"));

        json.Should().Contain("public sealed class ThingValueJsonConverter");
        json.Should().Contain("[global::System.Text.Json.Serialization.JsonConverter(typeof(ThingValueJsonConverter))]");
        var oe2004 = diagnostics.Should().ContainSingle(d => d.Id == "OE2004").Subject;
        oe2004.Severity.Should().Be(DiagnosticSeverity.Warning);
        oe2004.GetMessage().Should().Contain("Thing").And.Contain("decimal");
    }

    [Fact]
    public void Supported_value_type_does_not_report_OE2004()
    {
        var (_, diagnostics) = Run(Source("int", "ByValue"));
        diagnostics.Should().NotContain(d => d.Id == "OE2004");
    }

    [Theory]
    [InlineData("internal sealed")]
    [InlineData("public sealed")]
    public void Fallback_converter_accessibility_never_exceeds_the_enum(string modifiers)
    {
        var source = $$"""
            using LayeredCraft.OptimizedEnums;
            using LayeredCraft.OptimizedEnums.SystemTextJson;

            namespace MyApp.Domain;

            [OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByValue)]
            {{modifiers}} partial class Thing : OptimizedEnum<Thing, decimal>
            {
                public static readonly Thing A = new(1m, nameof(A));
                private Thing(decimal value, string name) : base(value, name) { }
            }
            """;
        var (driver, compilation) = GeneratorTestHelpers.GenerateFromSource(
            new VerifyTestOptions { SourceCode = source }, TestContext.Current.CancellationToken);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _, TestContext.Current.CancellationToken);

        output.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Should().BeEmpty();
    }
    [Theory]
    [InlineData("private sealed")]
    [InlineData("protected sealed")]
    [InlineData("private protected sealed")]
    [InlineData("protected internal sealed")]
    [InlineData("internal sealed")]
    [InlineData("public sealed")]
    public void Fallback_converter_for_nested_enum_compiles_for_every_accessibility(string modifiers)
    {
        var source = $$"""
            using LayeredCraft.OptimizedEnums;
            using LayeredCraft.OptimizedEnums.SystemTextJson;

            namespace MyApp.Domain;

            public partial class Outer
            {
                [OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByValue)]
                {{modifiers}} partial class Thing : OptimizedEnum<Thing, decimal>
                {
                    public static readonly Thing A = new(1m, nameof(A));
                    private Thing(decimal value, string name) : base(value, name) { }
                }
            }
            """;
        var (driver, compilation) = GeneratorTestHelpers.GenerateFromSource(
            new VerifyTestOptions { SourceCode = source }, TestContext.Current.CancellationToken);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _, TestContext.Current.CancellationToken);

        output.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Should().BeEmpty();
    }
}
