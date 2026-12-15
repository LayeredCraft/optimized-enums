namespace LayeredCraft.OptimizedEnums.SystemTextJson.Generator.Models;

internal static class JsonValueKind
{
    internal const string String = "string";
    internal const string Int = "int";
    internal const string Long = "long";
    internal const string Guid = "guid";
    internal const string Other = "other";

    // Value types that have a shared, reflection-free converter in LayeredCraft.OptimizedEnums.SystemTextJson.
    // Anything else keeps a generated public converter on the generic JsonSerializer path (not NativeAOT-safe).
    internal static string Classify(string valueType) => valueType switch
    {
        "string" or "global::System.String" => String,
        "int" or "global::System.Int32" => Int,
        "long" or "global::System.Int64" => Long,
        "global::System.Guid" => Guid,
        _ => Other,
    };
}
