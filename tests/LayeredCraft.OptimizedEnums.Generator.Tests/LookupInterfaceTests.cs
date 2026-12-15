using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace LayeredCraft.OptimizedEnums.Generator.Tests;

/// <summary>
/// Every generated enum implements <c>IOptimizedEnumLookup&lt;TSelf, TValue&gt;</c>.
/// </summary>
public class LookupInterfaceTests
{
    private const string Source = """
        using LayeredCraft.OptimizedEnums;

        namespace MyApp.Domain;

        public sealed partial class OrderStatus : OptimizedEnum<OrderStatus, int>
        {
            public static readonly OrderStatus Pending = new(1, nameof(Pending));
            public static readonly OrderStatus Paid = new(2, nameof(Paid));

            private OrderStatus(int value, string name) : base(value, name) { }
        }
        """;

    private static (string Generated, IReadOnlyList<Diagnostic> Errors) Run()
    {
        var (driver, compilation) = GeneratorTestHelpers.GenerateFromSource(
            new CodeGenerationOptions { SourceCode = Source, LanguageVersion = LanguageVersion.Latest });
        var result = driver.GetRunResult();
        var output = compilation.AddSyntaxTrees(result.GeneratedTrees);
        var errors = output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        return (string.Concat(result.GeneratedTrees.Select(t => t.ToString())), errors);
    }

    [Fact]
    public void EveryGeneratedEnumImplementsTheLookupInterface()
    {
        var (generated, errors) = Run();

        generated.Should().Contain("IOptimizedEnumLookup<global::MyApp.Domain.OrderStatus, int>");
        errors.Should().BeEmpty();
    }
}
