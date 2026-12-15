using Microsoft.CodeAnalysis;

namespace LayeredCraft.OptimizedEnums.SystemTextJson.Generator.Diagnostics;

internal static class DiagnosticDescriptors
{
    private const string Category = "OptimizedEnums.SystemTextJson";

    internal static readonly DiagnosticDescriptor MustInheritOptimizedEnum = new(
        "OE2001",
        "OptimizedEnumJsonConverter requires an OptimizedEnum subclass",
        "The class '{0}' must inherit from OptimizedEnum<TEnum, TValue> to use [OptimizedEnumJsonConverter]",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor MustBePartial = new(
        "OE2002",
        "OptimizedEnum class must be partial for JSON converter generation",
        "The class '{0}' must be declared as partial for [OptimizedEnumJsonConverter] source generation",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor UnknownConverterType = new(
        "OE2003",
        "Unknown OptimizedEnumJsonConverterType value",
        "The class '{0}' specifies an unknown OptimizedEnumJsonConverterType value '{1}'; valid values are ByName (0) and ByValue (1)",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor UnsupportedValueType = new(
        "OE2004",
        "OptimizedEnum value type has no shared JSON converter",
        "The class '{0}' uses value type '{1}' with ByValue JSON conversion; its generated converter uses the reflection-based JsonSerializer and is not NativeAOT-safe; use string, int, long or Guid, or convert by name",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor ContextNeedsExplicitConverter = new(
        "OE2005",
        "OptimizedEnum in a JsonSerializerContext needs an explicit JsonConverter",
        "The OptimizedEnum '{0}' is reachable from the JsonSerializerContext '{1}' in the same project, which cannot see a generator-stamped converter; add {2} to '{0}'",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor GeneratorInternalError = new(
        "OE9002",
        "OptimizedEnums SystemTextJson generator internal error",
        "An unexpected error occurred while generating the JSON converter for '{0}': {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
