using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Reflection;

namespace LayeredCraft.OptimizedEnums.Generator.Tests;

/// <summary>
/// Generated enums implement <c>IOptimizedEnumLookup&lt;TSelf, TValue&gt;</c> only when the compilation can see it, i.e.
/// the consumer resolved the net10.0 runtime asset. netstandard2.0 consumers keep today's output unchanged.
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

    private static string NetStandardRuntimePath() =>
        typeof(LookupInterfaceTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "NetStandardRuntimePath")
            .Value!;

    private static (string Generated, IReadOnlyList<Diagnostic> Errors) Run(string? runtimePath = null)
    {
        var (driver, compilation) = GeneratorTestHelpers.GenerateFromSource(
            new CodeGenerationOptions { SourceCode = Source, RuntimeAssemblyPath = runtimePath, LanguageVersion = LanguageVersion.Latest });
        var result = driver.GetRunResult();
        var output = compilation.AddSyntaxTrees(result.GeneratedTrees);
        var errors = output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        return (string.Concat(result.GeneratedTrees.Select(t => t.ToString())), errors);
    }

    [Fact]
    public void ANet10ConsumerGetsTheLookupInterface()
    {
        var (generated, errors) = Run();

        generated.Should().Contain("IOptimizedEnumLookup<global::MyApp.Domain.OrderStatus, int>");
        errors.Should().BeEmpty();
    }

    [Fact]
    public void ANetStandard2ConsumerGetsNoInterfaceAndStillCompiles()
    {
        var (generated, errors) = Run(NetStandardRuntimePath());

        generated.Should().NotContain("IOptimizedEnumLookup");
        generated.Should().Contain("TryFromValue");
        errors.Should().BeEmpty();
    }
}
