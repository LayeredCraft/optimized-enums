using LayeredCraft.OptimizedEnums.SystemTextJson.Generator.Diagnostics;

namespace LayeredCraft.OptimizedEnums.SystemTextJson.Generator.Models;

internal sealed record JsonConverterInfo(
    string? Namespace,
    string ClassName,
    string FullyQualifiedClassName,
    string ValueTypeFullyQualified,
    bool ValueTypeIsReferenceType,
    EquatableArray<string> ContainingTypeNames,
    OptimizedEnumJsonConverterType ConverterType,
    EquatableArray<DiagnosticInfo> Diagnostics,
    LocationInfo? Location,
    bool HasExplicitJsonConverter = false,
    string ConverterAccessibility = "public"
)
{
    // Location intentionally excluded from equality — position-only changes should not
    // bust the incremental cache and trigger unnecessary re-emission.
    public bool Equals(JsonConverterInfo? other) =>
        other is not null
        && Namespace == other.Namespace
        && ClassName == other.ClassName
        && FullyQualifiedClassName == other.FullyQualifiedClassName
        && ValueTypeFullyQualified == other.ValueTypeFullyQualified
        && ValueTypeIsReferenceType == other.ValueTypeIsReferenceType
        && ContainingTypeNames == other.ContainingTypeNames
        && ConverterType == other.ConverterType
        && Diagnostics == other.Diagnostics
        && HasExplicitJsonConverter == other.HasExplicitJsonConverter
        && ConverterAccessibility == other.ConverterAccessibility;

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Namespace);
        hash.Add(ClassName);
        hash.Add(FullyQualifiedClassName);
        hash.Add(ValueTypeFullyQualified);
        hash.Add(ValueTypeIsReferenceType);
        hash.Add(ContainingTypeNames);
        hash.Add(ConverterType);
        hash.Add(Diagnostics);
        hash.Add(HasExplicitJsonConverter);
        hash.Add(ConverterAccessibility);
        return hash.ToHashCode();
    }
}
