# Migrating to 2.0

2.0.0 is a major release with deliberate breaking changes. Supported consumer frameworks are **net10.0 and net11.0**. Package IDs are unchanged: `LayeredCraft.OptimizedEnums`, `LayeredCraft.OptimizedEnums.SystemTextJson`, `LayeredCraft.OptimizedEnums.EFCore`.

| # | Change | What to do |
|---|---|---|
| 1 | net8.0, net9.0 and `netstandard2.0` consumers are unsupported (restore fails with NU1202) | Stay on 1.x, or move to net10.0+ |
| 2 | `[OptimizedEnumJsonConverter]` and `[OptimizedEnumEfCore]` are real public types in the package assemblies, no longer injected as source (fixes CS0436) | Rebuild. Namespaces are unchanged. Remove any `PrivateAssets` or `OptimizedEnumsSystemTextJsonGenerator=false` workaround |
| 3 | Generated enums always implement `IOptimizedEnumLookup<TSelf, TValue>` | Rebuild enum assemblies; no source change |
| 4 | For `string`/`int`/`long`/`Guid` ByValue and all ByName, the generated per-enum converter is replaced by a shared converter stamped via `[JsonConverter]` | Rebuild. JSON accepted and rejected is unchanged. Code that referenced the old generated converter by `typeof(OrderStatusNameJsonConverter)` must use the shared converter |
| 5 | Same-assembly `JsonSerializerContext` needs an explicit `[JsonConverter(typeof(...))]` on the enum | Add the attribute named by warning **OE2005**. Plain `JsonSerializer` and cross-assembly contexts need nothing |
| 6 | Other ByValue value types keep a generated converter, now **public**, and report warning **OE2004** | Use a supported value type or `ByName`, or accept the warning |
| 7 | The STJ package no longer depends on System.Text.Json 9.x | Inbox on net10.0+ |
| 8 | Generated converter types are no longer `internal` per-enum classes | See 4 |

## Same-assembly JsonSerializerContext

```csharp
// Before (1.x, generated internal converter)
[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByValue)]
public sealed partial class OrderStatus : OptimizedEnum<OrderStatus, int> { ... }

// After (2.0, context in the same project)
[JsonConverter(typeof(OptimizedEnumInt32ValueJsonConverter<OrderStatus>))]
[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByValue)]
public sealed partial class OrderStatus : OptimizedEnum<OrderStatus, int> { ... }
```

The generator skips stamping when `[JsonConverter]` is already present, so both attributes may be kept.

## Analyzer-only installs

Installing only `LayeredCraft.OptimizedEnums.SystemTextJson` does not run the core generator (the dependency on the core package excludes `Build` and `Analyzers`). Install the core package alongside it where you define enums.
