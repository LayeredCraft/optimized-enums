# Changelog

All notable changes to this project will be documented here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

## [2.0.0]

### Breaking
- Supported frameworks are **net10.0 and net11.0**; net8.0, net9.0 and `netstandard2.0` consumers are no longer supported. See the [migration guide](migration-2.0.md).
- `[OptimizedEnumJsonConverter]`, `OptimizedEnumJsonConverterType` and `[OptimizedEnumEfCore]` are public types in package assemblies instead of injected source (removes CS0436/SYSLIB1220 traps). The `OptimizedEnumsSystemTextJsonGenerator` opt-out is gone.
- Generated per-enum JSON converters are replaced by shared converters for `string`/`int`/`long`/`Guid` ByValue and all ByName.
- A same-assembly `JsonSerializerContext` requires an explicit `[JsonConverter]` on the enum.
- EF Core support is EF Core 10 and 11 (net10.0, net11.0); EF Core 8 and 9 users stay on 1.x.
- Generated EF Core converters and the per-enum `Has<Enum>Conversion…` extension class are now `public` for public enums (previously always `internal`), so another assembly or an EF Core compiled model can use them. Internal enums keep internal converters.
- `int`/`long` ByValue enums no longer honor `JsonSerializerOptions.NumberHandling`; the shared converters read and write JSON numbers only.
- `LayeredCraft.OptimizedEnums.SystemTextJson` and `LayeredCraft.OptimizedEnums.EFCore` no longer flow the core generator transitively; install `LayeredCraft.OptimizedEnums` where enums are defined.

### Added
- `IOptimizedEnumLookup<TSelf, TValue>` static-abstract lookup interface, implemented by every generated enum
- Shared, reflection-free, strict converters: `OptimizedEnumNameJsonConverter<,>`, `OptimizedEnumStringValueJsonConverter<>`, `OptimizedEnumInt32ValueJsonConverter<>`, `OptimizedEnumInt64ValueJsonConverter<>`, `OptimizedEnumGuidValueJsonConverter<>`
- `OE2004` (warning): ByValue enum with a value type that has no shared converter (public, non-AOT fallback emitted)
- `OE2005` (warning, analyzer): stamped enum reachable from a same-assembly `JsonSerializerContext` without an explicit `[JsonConverter]`
- Repeatable package-consumer checks (`tests/PackageConsumers`) and a CI job for them, including NativeAOT
- `OptimizedEnum<TEnum>` single-parameter base class for `int`-valued enums
- `LayeredCraft.OptimizedEnums.SystemTextJson` package with `[OptimizedEnumJsonConverter]` (`ByName` / `ByValue`) and `OE2001`–`OE2003`

### Changed
- Generator now triggers on `OptimizedEnum<TEnum, TValue>` inheritance rather than `[OptimizedEnum]` attribute
- `OE0001` base-type check moved before partial check — unrelated classes no longer receive false diagnostics

### Removed
- `OptimizedEnumAttribute` — no longer needed
- `OE0002` (must be sealed) — `sealed` is now optional
- `OE0003` (must inherit) — superseded by inheritance-based triggering
