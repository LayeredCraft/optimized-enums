using System.Reflection;
using LayeredCraft.OptimizedEnums.SystemTextJson.Generator.Diagnostics;
using LayeredCraft.OptimizedEnums.SystemTextJson.Generator.Models;
using Microsoft.CodeAnalysis;

namespace LayeredCraft.OptimizedEnums.SystemTextJson.Generator.Emitters;

internal static class JsonConverterEmitter
{
    private static string GeneratedCodeAttribute { get; } = BuildGeneratedCodeAttribute();

    private static string BuildGeneratedCodeAttribute()
    {
        // The generator name is fixed (not read from the assembly) because all generators now live in one project and the
        // assembly name differs per build flavor; the emitted attribute must stay identical to previous releases.
        const string GeneratorName = "LayeredCraft.OptimizedEnums.SystemTextJson.Generator";
        var asm = Assembly.GetExecutingAssembly();
        return $"""[global::System.CodeDom.Compiler.GeneratedCode("{GeneratorName}", "{asm.GetName().Version}")]""";
    }

    internal static void Generate(SourceProductionContext context, JsonConverterInfo info)
    {
        var converterSuffix = info.ConverterType == OptimizedEnumJsonConverterType.ByName ? "Name" : "Value";
        var converterClassName = $"{info.ClassName}{converterSuffix}JsonConverter";
        var hintName = info.FullyQualifiedClassName.Replace("global::", "") + ".SystemTextJson.g.cs";

        var model = new
        {
            GeneratedCodeAttribute,
            ConverterClassName = converterClassName,
            info.ClassName,
            info.FullyQualifiedClassName,
            info.ValueTypeFullyQualified,
            info.ValueTypeIsReferenceType,
            ValueKind = ClassifyValueKind(info.ValueTypeFullyQualified),
            IsByName = info.ConverterType == OptimizedEnumJsonConverterType.ByName,
            Preamble = BuildPreamble(info),
            Suffix = BuildSuffix(info),
        };

        try
        {
            var source = TemplateHelper.Render("Templates.JsonConverter.scriban", model);
            context.AddSource(hintName, source);
        }
        catch (Exception ex)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.GeneratorInternalError,
                info.Location?.ToLocation(),
                info.ClassName,
                ex.Message));
        }
    }

    // Value types the generated converter reads and writes with direct Utf8JsonReader/Utf8JsonWriter calls, which
    // keeps it free of the reflection-based generic JsonSerializer (IL2026/IL3050) under NativeAOT. Anything else
    // keeps the generic path, which is not AOT-safe and is documented as such.
    private static string ClassifyValueKind(string valueType) => valueType switch
    {
        "string" or "global::System.String" => "string",
        "int" or "global::System.Int32" => "int",
        "long" or "global::System.Int64" => "long",
        "global::System.Guid" => "guid",
        _ => "other",
    };

    private static string BuildPreamble(JsonConverterInfo info)
    {
        if (info.Namespace is null && info.ContainingTypeNames.Length == 0)
            return string.Empty;

        var sb = new System.Text.StringBuilder();
        if (info.Namespace is not null)
            sb.Append("namespace ").Append(info.Namespace).Append(";\n\n");

        foreach (var ct in info.ContainingTypeNames)
            sb.Append(ct).Append("\n{\n");

        return sb.ToString();
    }

    private static string BuildSuffix(JsonConverterInfo info)
    {
        if (info.ContainingTypeNames.Length == 0)
            return string.Empty;

        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < info.ContainingTypeNames.Length; i++)
            sb.Append("\n}");

        return sb.ToString();
    }
}
