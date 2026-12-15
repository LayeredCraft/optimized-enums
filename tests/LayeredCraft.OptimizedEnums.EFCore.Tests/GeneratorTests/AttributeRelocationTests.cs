using Microsoft.CodeAnalysis;

namespace LayeredCraft.OptimizedEnums.EFCore.Tests.GeneratorTests;

/// <summary>
/// 2.0: <c>[OptimizedEnumEfCore]</c> is a real public type in the EFCore runtime assembly. The generator must not
/// inject a second copy into the consuming compilation (the duplicate caused CS0436).
/// </summary>
public class AttributeRelocationTests
{
    private const string Source = """
        using LayeredCraft.OptimizedEnums;
        using LayeredCraft.OptimizedEnums.EFCore;

        namespace MyApp.Domain;

        [OptimizedEnumEfCore(OptimizedEnumEfCoreStorage.ByValue)]
        public sealed partial class OrderStatus : OptimizedEnum<OrderStatus, int>
        {
            public static readonly OrderStatus Pending = new(1, nameof(Pending));

            private OrderStatus(int value, string name) : base(value, name) { }
        }
        """;

    [Fact]
    public void TheGeneratorDoesNotInjectTheAttributeSource()
    {
        var (driver, _) = GeneratorTestHelpers.GenerateFromSource(
            new VerifyTestOptions { SourceCode = Source }, TestContext.Current.CancellationToken);

        var hintNames = driver.GetRunResult().Results.SelectMany(r => r.GeneratedSources).Select(s => s.HintName);

        hintNames.Should().NotContain(h => h.Contains("OptimizedEnumEfCoreAttribute"));
    }

    [Fact]
    public void ACompilationReferencingTheRuntimeAssemblyHasNoCS0436()
    {
        var (driver, compilation) = GeneratorTestHelpers.GenerateFromSource(
            new VerifyTestOptions { SourceCode = Source }, TestContext.Current.CancellationToken);

        var output = compilation.AddSyntaxTrees(driver.GetRunResult().GeneratedTrees);
        var diagnostics = output.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(d => d.Id == "CS0436").ToList();

        diagnostics.Should().BeEmpty();
    }
}
