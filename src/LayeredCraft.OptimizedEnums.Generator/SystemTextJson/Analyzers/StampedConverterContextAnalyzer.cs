using System.Collections.Immutable;
using LayeredCraft.OptimizedEnums.SystemTextJson.Generator.Diagnostics;
using LayeredCraft.OptimizedEnums.SystemTextJson.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace LayeredCraft.OptimizedEnums.SystemTextJson.Generator.Analyzers;

/// <summary>
/// Reports OptimizedEnums whose converter is stamped by the generator but that are reachable from a
/// <c>JsonSerializerContext</c> in the same compilation. Generators cannot see each other's output, so the context
/// generator ignores the stamped <c>[JsonConverter]</c> and the enum fails at runtime.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StampedConverterContextAnalyzer : DiagnosticAnalyzer
{
    private const string ContextMetadataName = "System.Text.Json.Serialization.JsonSerializerContext";
    private const string SerializableMetadataName = "System.Text.Json.Serialization.JsonSerializableAttribute";
    private const string JsonConverterMetadataName = "System.Text.Json.Serialization.JsonConverterAttribute";
    private const string SourceGenOptionsMetadataName = "System.Text.Json.Serialization.JsonSourceGenerationOptionsAttribute";
    private const string EnumAttributeMetadataName = "LayeredCraft.OptimizedEnums.SystemTextJson.OptimizedEnumJsonConverterAttribute";
    private const string OptimizedEnumBaseMetadataName = "LayeredCraft.OptimizedEnums.OptimizedEnum`2";
    private const string GeneratedFileSuffix = ".SystemTextJson.g.cs";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticDescriptors.ContextNeedsExplicitConverter];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            var symbols = Symbols.TryCreate(start.Compilation);
            if (symbols is null)
                return;

            start.RegisterSymbolAction(
                ctx => AnalyzeContext(ctx, symbols),
                SymbolKind.NamedType);
        });
    }

    private static void AnalyzeContext(SymbolAnalysisContext context, Symbols symbols)
    {
        if (context.Symbol is not INamedTypeSymbol contextType || !DerivesFrom(contextType, symbols.Context))
            return;

        var registered = GetRegisteredConverters(contextType, symbols);
        var visited = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        var reported = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        var includeFields = HasIncludeFields(contextType, symbols);

        foreach (var attribute in contextType.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, symbols.Serializable)
                || attribute.ConstructorArguments.Length == 0
                || attribute.ConstructorArguments[0].Value is not ITypeSymbol root)
                continue;

            var location = attribute.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken).GetLocation()
                ?? contextType.Locations.FirstOrDefault();
            Visit(root, contextType, location, registered, visited, reported, includeFields, symbols, context);
        }
    }

    private static void Visit(
        ITypeSymbol type,
        INamedTypeSymbol contextType,
        Location? location,
        HashSet<INamedTypeSymbol> registered,
        HashSet<ITypeSymbol> visited,
        HashSet<ITypeSymbol> reported,
        bool includeFields,
        Symbols symbols,
        SymbolAnalysisContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();

        if (type is IArrayTypeSymbol array)
        {
            Visit(array.ElementType, contextType, location, registered, visited, reported, includeFields, symbols, context);
            return;
        }

        if (type is not INamedTypeSymbol annotated)
            return;

        // Nullable annotations must not affect identity or the suggested registration ("Color?" is not a valid type argument).
        var named = (INamedTypeSymbol)annotated.WithNullableAnnotation(NullableAnnotation.None);
        if (!visited.Add(named))
            return;

        // A converter registered on the context, or declared on the type itself, owns that type's whole contract: neither its
        // type arguments nor its members are walked. (A generator-stamped enum is handled below.)
        if (registered.Any(r => ConvertsType(r, named, symbols)))
            return;

        if (!HasStampedConverterAttribute(named, symbols)
            && named.GetAttributes().Any(x => SymbolEqualityComparer.Default.Equals(x.AttributeClass, symbols.JsonConverter)))
            return;

        // Only Nullable<T> and collection/dictionary element types are part of the contract; any other generic type is
        // walked through its members (which already carry the substituted type arguments).
        var hasElements = false;
        foreach (var element in GetElementTypes(named))
        {
            hasElements = true;
            Visit(element, contextType, location, registered, visited, reported, includeFields, symbols, context);
        }

        // Deliberately conservative: a collection's other members are not part of its contract, and any enumerable type is
        // left alone rather than guessing at System.Text.Json's contract rules.
        if (hasElements || named.AllInterfaces.Any(i => i.SpecialType == SpecialType.System_Collections_IEnumerable))
            return;

        if (!SymbolEqualityComparer.Default.Equals(named.ContainingAssembly, symbols.Compilation.Assembly))
            return;

        if (HasStampedConverterAttribute(named, symbols))
        {
            if (!HasExplicitConverter(named, symbols)
                && !registered.Any(r => ConvertsType(r, named, symbols))
                && reported.Add(named))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.ContextNeedsExplicitConverter,
                    location,
                    named.Name,
                    contextType.Name,
                    DescribeRequiredRegistration(named, symbols)));
            }

            return;
        }

        for (var current = named; current is not null && SymbolEqualityComparer.Default.Equals(current.ContainingAssembly, symbols.Compilation.Assembly); current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (member.IsStatic || member.DeclaredAccessibility != Accessibility.Public)
                    continue;

                // A member-level [JsonConverter] is an explicit registration for that member.
                if (member.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, symbols.JsonConverter)))
                    continue;

                if (IsAlwaysIgnored(member, symbols))
                    continue;

                // Public fields are not part of the contract unless [JsonInclude] or IncludeFields = true.
                if (member is IFieldSymbol && !includeFields && !HasJsonInclude(member, symbols))
                    continue;

                // Indexers are never part of the JSON contract.
                if (member is IPropertySymbol { IsIndexer: true })
                    continue;

                var memberType = member switch
                {
                    IPropertySymbol property => property.Type,
                    IFieldSymbol field => field.Type,
                    _ => null,
                };

                if (memberType is not null)
                    Visit(memberType, contextType, location, registered, visited, reported, includeFields, symbols, context);
            }
        }
    }

    // [JsonIgnore] without a Condition (or with Condition = Always) removes the member from the contract entirely.
    private static bool IsAlwaysIgnored(ISymbol member, Symbols symbols)
    {
        if (symbols.JsonIgnore is null)
            return false;

        foreach (var attribute in member.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, symbols.JsonIgnore))
                continue;

            var condition = attribute.NamedArguments.FirstOrDefault(a => a.Key == "Condition");
            return condition.Key is null || condition.Value.Value is 1;
        }

        return false;
    }

    // Nullable<T> and KeyValuePair<,> contribute their type arguments; collections and dictionaries contribute their IEnumerable<T>
    // element type (a dictionary's element is a KeyValuePair, which is then visited like any other type so converter ownership applies).
    private static IEnumerable<ITypeSymbol> GetElementTypes(INamedTypeSymbol type)
    {
        if (type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
            || type is { Name: "KeyValuePair", TypeArguments.Length: 2 })
        {
            foreach (var argument in type.TypeArguments)
                yield return argument;

            yield break;
        }

        // AllInterfaces excludes the type itself, so IEnumerable<T> is checked separately.
        if (type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
            yield return type.TypeArguments[0];

        foreach (var implemented in type.AllInterfaces)
        {
            if (implemented.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
                yield return implemented.TypeArguments[0];
        }
    }

    // A registered converter covers a type only if it derives from JsonConverter<type> (shared converters do, too).
    private static bool ConvertsType(INamedTypeSymbol converter, INamedTypeSymbol type, Symbols symbols)
    {
        for (var current = converter.BaseType; current is not null; current = current.BaseType)
        {
            if (symbols.JsonConverterOfT is not null
                && SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, symbols.JsonConverterOfT)
                && current.TypeArguments.Length == 1
                && SymbolEqualityComparer.Default.Equals(current.TypeArguments[0], type))
                return true;
        }

        return false;
    }

    private static bool HasJsonInclude(ISymbol member, Symbols symbols) =>
        symbols.JsonInclude is not null
        && member.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, symbols.JsonInclude));

    private static bool HasIncludeFields(INamedTypeSymbol contextType, Symbols symbols) =>
        contextType.GetAttributes().Any(a =>
            SymbolEqualityComparer.Default.Equals(a.AttributeClass, symbols.SourceGenOptions)
            && a.NamedArguments.Any(n => n.Key == "IncludeFields" && n.Value.Value is true));

    private static bool HasStampedConverterAttribute(INamedTypeSymbol type, Symbols symbols) =>
        type.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, symbols.EnumAttribute));

    // The generator's own stamp lives in a generated "*.SystemTextJson.g.cs" tree; anything else is source-authored.
    private static bool HasExplicitConverter(INamedTypeSymbol type, Symbols symbols) =>
        type.GetAttributes().Any(a =>
            SymbolEqualityComparer.Default.Equals(a.AttributeClass, symbols.JsonConverter)
            && a.ApplicationSyntaxReference?.SyntaxTree.FilePath.EndsWith(GeneratedFileSuffix, StringComparison.Ordinal) != true);

    private static HashSet<INamedTypeSymbol> GetRegisteredConverters(INamedTypeSymbol contextType, Symbols symbols)
    {
        var registered = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        foreach (var attribute in contextType.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, symbols.SourceGenOptions))
                continue;

            foreach (var argument in attribute.NamedArguments)
            {
                if (argument.Key != "Converters")
                    continue;

                foreach (var value in argument.Value.Values)
                {
                    if (value.Value is INamedTypeSymbol converter)
                        registered.Add(converter);
                }
            }
        }

        return registered;
    }

    private static string DescribeRequiredRegistration(INamedTypeSymbol type, Symbols symbols)
    {
        var attribute = type.GetAttributes().First(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, symbols.EnumAttribute));
        var byValue = attribute.ConstructorArguments.Length > 0 && attribute.ConstructorArguments[0].Value is 1;

        var enumBase = type.BaseType;
        while (enumBase is not null && !SymbolEqualityComparer.Default.Equals(enumBase.OriginalDefinition, symbols.OptimizedEnumBase))
            enumBase = enumBase.BaseType;

        var valueType = enumBase?.TypeArguments[1];
        var name = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        if (valueType is null)
            return "an explicit [JsonConverter]";

        var valueTypeName = valueType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        if (!byValue)
            return $"[JsonConverter(typeof(OptimizedEnumNameJsonConverter<{name}, {valueTypeName}>))]";

        return JsonValueKind.Classify(valueType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)) switch
        {
            JsonValueKind.String => $"[JsonConverter(typeof(OptimizedEnumStringValueJsonConverter<{name}>))]",
            JsonValueKind.Int => $"[JsonConverter(typeof(OptimizedEnumInt32ValueJsonConverter<{name}>))]",
            JsonValueKind.Long => $"[JsonConverter(typeof(OptimizedEnumInt64ValueJsonConverter<{name}>))]",
            JsonValueKind.Guid => $"[JsonConverter(typeof(OptimizedEnumGuidValueJsonConverter<{name}>))]",
            _ => $"an explicit [JsonConverter] with a hand-written converter (no shared converter exists for value type '{valueTypeName}')",
        };
    }

    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseType))
                return true;
        }

        return false;
    }

    private sealed class Symbols
    {
        private Symbols(
            Compilation compilation,
            INamedTypeSymbol context,
            INamedTypeSymbol serializable,
            INamedTypeSymbol jsonConverter,
            INamedTypeSymbol sourceGenOptions,
            INamedTypeSymbol enumAttribute,
            INamedTypeSymbol optimizedEnumBase)
        {
            Compilation = compilation;
            Context = context;
            Serializable = serializable;
            JsonConverter = jsonConverter;
            SourceGenOptions = sourceGenOptions;
            EnumAttribute = enumAttribute;
            OptimizedEnumBase = optimizedEnumBase;
            JsonIgnore = compilation.GetTypeByMetadataName("System.Text.Json.Serialization.JsonIgnoreAttribute");
        }

        internal INamedTypeSymbol? JsonIgnore { get; }
        internal INamedTypeSymbol? JsonConverterOfT =>
            Compilation.GetTypeByMetadataName("System.Text.Json.Serialization.JsonConverter`1");
        internal INamedTypeSymbol? JsonInclude =>
            Compilation.GetTypeByMetadataName("System.Text.Json.Serialization.JsonIncludeAttribute");

        internal Compilation Compilation { get; }
        internal INamedTypeSymbol Context { get; }
        internal INamedTypeSymbol Serializable { get; }
        internal INamedTypeSymbol JsonConverter { get; }
        internal INamedTypeSymbol SourceGenOptions { get; }
        internal INamedTypeSymbol EnumAttribute { get; }
        internal INamedTypeSymbol OptimizedEnumBase { get; }

        internal static Symbols? TryCreate(Compilation compilation)
        {
            var context = compilation.GetTypeByMetadataName(ContextMetadataName);
            var serializable = compilation.GetTypeByMetadataName(SerializableMetadataName);
            var jsonConverter = compilation.GetTypeByMetadataName(JsonConverterMetadataName);
            var options = compilation.GetTypeByMetadataName(SourceGenOptionsMetadataName);
            var enumAttribute = compilation.GetTypeByMetadataName(EnumAttributeMetadataName);
            var enumBase = compilation.GetTypeByMetadataName(OptimizedEnumBaseMetadataName);

            return context is null || serializable is null || jsonConverter is null || options is null
                   || enumAttribute is null || enumBase is null
                ? null
                : new Symbols(compilation, context, serializable, jsonConverter, options, enumAttribute, enumBase);
        }
    }
}
