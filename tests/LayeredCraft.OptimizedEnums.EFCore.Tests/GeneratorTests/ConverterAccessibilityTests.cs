using Microsoft.CodeAnalysis;

namespace LayeredCraft.OptimizedEnums.EFCore.Tests.GeneratorTests;

/// <summary>
/// Generated converters and per-property helpers take the enum's accessibility. EF Core compiled models (and the
/// DbContext assembly in a layered solution) construct them from another assembly, so they cannot be internal when
/// the enum is public.
/// </summary>
public class ConverterAccessibilityTests
{
    private static Compilation Generate(string modifiers)
    {
        var source = $$"""
            using LayeredCraft.OptimizedEnums;
            using LayeredCraft.OptimizedEnums.EFCore;

            namespace MyApp.Domain;

            [OptimizedEnumEfCore]
            {{modifiers}} partial class OrderStatus : OptimizedEnum<OrderStatus, int>
            {
                public static readonly OrderStatus Pending = new(1, nameof(Pending));
                private OrderStatus(int value, string name) : base(value, name) { }
            }
            """;
        var (driver, compilation) = GeneratorTestHelpers.GenerateFromSource(
            new VerifyTestOptions { SourceCode = source }, TestContext.Current.CancellationToken);
        return compilation.AddSyntaxTrees(driver.GetRunResult().GeneratedTrees);
    }

    [Theory]
    [InlineData("public sealed", Accessibility.Public)]
    [InlineData("internal sealed", Accessibility.Internal)]
    public void Converters_and_helpers_follow_the_enum_accessibility(string modifiers, Accessibility expected)
    {
        var compilation = Generate(modifiers);

        foreach (var name in new[]
                 {
                     "MyApp.Domain.OrderStatusValueConverter",
                     "MyApp.Domain.OrderStatusNameConverter",
                     "MyApp.Domain.MyApp_Domain_OrderStatusEfCoreExtensions",
                 })
        {
            var type = compilation.GetTypeByMetadataName(name);
            type.Should().NotBeNull(name);
            type!.DeclaredAccessibility.Should().Be(expected, name);
        }

        compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
    }
}
