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

    private const string SharedNamespace = "global::LayeredCraft.OptimizedEnums.SystemTextJson.";

    internal static void Generate(SourceProductionContext context, JsonConverterInfo info)
    {
        // Explicit [JsonConverter] already registers a converter; stamping again would be CS0579.
        if (info.HasExplicitJsonConverter)
            return;

        var valueKind = JsonValueKind.Classify(info.ValueTypeFullyQualified);
        var isByName = info.ConverterType == OptimizedEnumJsonConverterType.ByName;
        var sharedConverter = (isByName, valueKind) switch
        {
            (true, _) => $"{SharedNamespace}OptimizedEnumNameJsonConverter<{info.FullyQualifiedClassName}, {info.ValueTypeFullyQualified}>",
            (_, JsonValueKind.String) => $"{SharedNamespace}OptimizedEnumStringValueJsonConverter<{info.FullyQualifiedClassName}>",
            (_, JsonValueKind.Int) => $"{SharedNamespace}OptimizedEnumInt32ValueJsonConverter<{info.FullyQualifiedClassName}>",
            (_, JsonValueKind.Long) => $"{SharedNamespace}OptimizedEnumInt64ValueJsonConverter<{info.FullyQualifiedClassName}>",
            (_, JsonValueKind.Guid) => $"{SharedNamespace}OptimizedEnumGuidValueJsonConverter<{info.FullyQualifiedClassName}>",
            _ => null,
        };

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
            ValueKind = valueKind,
            IsByName = isByName,
            SharedConverter = sharedConverter,
            Accessibility = info.IsPubliclyAccessible ? "public" : "internal",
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
