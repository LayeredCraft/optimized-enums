using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace LayeredCraft.OptimizedEnums.SystemTextJson.Tests;

/// <summary>
/// 2.0: <c>[OptimizedEnumJsonConverter]</c> is a real public type in the converters assembly. The generator must not
/// inject a second copy into the consuming compilation (that duplicate caused CS0436 for any app that also references
/// an enum assembly built with the generator).
/// </summary>
public class AttributeRelocationTests
{
    private const string Source = """
        using LayeredCraft.OptimizedEnums;
        using LayeredCraft.OptimizedEnums.SystemTextJson;

        namespace MyApp.Domain;

        [OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByName)]
        public sealed partial class OrderStatus : OptimizedEnum<OrderStatus, int>
        {
            public static readonly OrderStatus Pending = new(1, nameof(Pending));

            private OrderStatus(int value, string name) : base(value, name) { }
        }
        """;

    [Fact]
    public void TheGeneratorDoesNotInjectTheAttributeSource()
    {
        var (driver, _) = GeneratorTestHelpers.GenerateFromSource(new VerifyTestOptions { SourceCode = Source }, TestContext.Current.CancellationToken);

        var hintNames = driver.GetRunResult().Results.SelectMany(r => r.GeneratedSources).Select(s => s.HintName);

        hintNames.Should().NotContain(h => h.Contains("OptimizedEnumJsonConverterAttribute"));
    }

    [Fact]
    public void ACompilationReferencingTheConvertersAssemblyHasNoCS0436()
    {
        var (driver, compilation) = GeneratorTestHelpers.GenerateFromSource(new VerifyTestOptions { SourceCode = Source }, TestContext.Current.CancellationToken);

        var output = compilation.AddSyntaxTrees(driver.GetRunResult().GeneratedTrees);
        var diagnostics = output.GetDiagnostics(TestContext.Current.CancellationToken).Where(d => d.Id == "CS0436").ToList();

        diagnostics.Should().BeEmpty();
    }
}
