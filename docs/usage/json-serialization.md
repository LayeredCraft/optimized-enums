# JSON Serialization (System.Text.Json)

The `LayeredCraft.OptimizedEnums.SystemTextJson` package adds strict, zero-reflection `JsonConverter` support for your OptimizedEnum types. Decorate a class with `[OptimizedEnumJsonConverter]` and the generator wires up a shared converter via `[JsonConverter]` automatically. Requires **net10.0 or net11.0** (2.0+).

## Installation

Install the SystemTextJson package. The core `LayeredCraft.OptimizedEnums` package is pulled in automatically as a dependency — only one `dotnet add` is needed:

=== ".NET CLI"

    ```bash
    dotnet add package LayeredCraft.OptimizedEnums.SystemTextJson
    ```

=== "Package Manager"

    ```powershell
    Install-Package LayeredCraft.OptimizedEnums.SystemTextJson
    ```

=== "PackageReference"

    ```xml
    <PackageReference Include="LayeredCraft.OptimizedEnums.SystemTextJson" Version="x.x.x" />
    ```

## The Attribute

Two serialization strategies are available, controlled by the `OptimizedEnumJsonConverterType` enum:

| Strategy | Value | JSON representation | Deserialization input |
|---|---|---|---|
| `ByName` | `0` | `"Pending"` (the Name string) | JSON string |
| `ByValue` | `1` | `1` (the underlying Value) | JSON number / string / bool depending on TValue |

Apply the attribute to your OptimizedEnum class:

```csharp
using LayeredCraft.OptimizedEnums;
using LayeredCraft.OptimizedEnums.SystemTextJson;

[OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByName)]
public sealed partial class OrderStatus : OptimizedEnum<OrderStatus, int>
{
    public static readonly OrderStatus Pending = new(1, nameof(Pending));
    public static readonly OrderStatus Paid    = new(2, nameof(Paid));
    public static readonly OrderStatus Shipped = new(3, nameof(Shipped));

    private OrderStatus(int value, string name) : base(value, name) { }
}
```

That is all the user code required. The generator handles everything else.

## What Gets Generated

For `string`, `int`, `long` and `Guid` value types with `ByValue`, and for `ByName` with any value type, the generator emits **no converter class**. It stamps a shared converter from the package onto your type:

```csharp
[JsonConverter(typeof(global::LayeredCraft.OptimizedEnums.SystemTextJson.OptimizedEnumNameJsonConverter<global::MyApp.Domain.OrderStatus, int>))]
partial class OrderStatus { }
```

The shared converters are public, sealed and reflection-free. They call the enum's generated `TryFromName` / `TryFromValue` through the static abstract `IOptimizedEnumLookup<TEnum, TValue>` interface that every generated enum implements.

| Strategy and value type | Shared converter |
|---|---|
| `ByName`, any value type | `OptimizedEnumNameJsonConverter<TEnum, TValue>` |
| `ByValue`, `string` | `OptimizedEnumStringValueJsonConverter<TEnum>` |
| `ByValue`, `int` | `OptimizedEnumInt32ValueJsonConverter<TEnum>` |
| `ByValue`, `long` | `OptimizedEnumInt64ValueJsonConverter<TEnum>` |
| `ByValue`, `Guid` | `OptimizedEnumGuidValueJsonConverter<TEnum>` |

You can also use any of these directly with your own `[JsonConverter(typeof(...))]`, without `[OptimizedEnumJsonConverter]`.

## ByName Strategy

Serializes using the member's **Name** string. Deserialization calls `TryFromName` (ordinal, case-sensitive) and accepts only a JSON string. An unrecognised name or wrong token throws `JsonException`.

```json
{ "status": "Pending" }
```

## ByValue Strategy

Serializes using the member's **Value**. Deserialization accepts only the exact JSON token for the value type (a JSON number for `int`/`long`, a string for `string`/`Guid`), then calls `TryFromValue`. An unrecognised value or wrong token throws `JsonException`.

```json
{ "status": 1 }
```

### Other value types (OE2004)

For a `ByValue` enum whose value type has no shared converter (for example `decimal`), the generator emits a **public** generated converter that uses the generic `JsonSerializer` for the raw value. That path is not NativeAOT-safe, so the generator reports warning [OE2004](../advanced/diagnostics.md#oe2004-value-type-has-no-shared-json-converter). Use `string`, `int`, `long` or `Guid`, or `ByName`.

## Using a JsonSerializerContext

!!! warning "Same-assembly contexts need an explicit converter"
    A `JsonSerializerContext` in the **same project** as your enum cannot see the `[JsonConverter]` that the generator stamps, because one source generator cannot see another's output. The enum then falls back to the default object converter and fails at runtime. Write the attribute yourself:

    ```csharp
    [JsonConverter(typeof(OptimizedEnumNameJsonConverter<OrderStatus, int>))]
    [OptimizedEnumJsonConverter(OptimizedEnumJsonConverterType.ByName)]
    public sealed partial class OrderStatus : OptimizedEnum<OrderStatus, int> { ... }
    ```

    When an explicit `[JsonConverter]` is present the generator does not stamp a second one. Analyzer warning [OE2005](../advanced/diagnostics.md#oe2005-optimizedenum-in-a-jsonserializercontext-needs-an-explicit-jsonconverter) names the enum, the context and the exact attribute to add.

| Scenario | Works with the stamped converter? |
|---|---|
| Plain `JsonSerializer` | Yes |
| `JsonSerializerContext` in **another assembly** than the enum | Yes |
| `JsonSerializerContext` in the **same assembly** as the enum | No: add an explicit `[JsonConverter]` (OE2005 warns) |

Explicit registrations are also recognised when placed on a member (`[JsonConverter]` on a property) or on the context via `[JsonSourceGenerationOptions(Converters = [...])]`.

## AOT and Trimming Safety

The shared converters are reflection-free and annotated `IsAotCompatible`: no `MakeGenericType`, no `Delegate.CreateDelegate`, and lookups are generated static dictionaries. NativeAOT publish with reflection-based serialization disabled is covered by the package-consumer checks (`tests/PackageConsumers`). The only non-AOT-safe path is the OE2004 fallback converter.

## Strictness

The converters reject, with `JsonException`: wrong case in names, wrong JSON token types, and unknown names or values. Behavior is unchanged from the 1.x generated converters.

## Diagnostics

The SystemTextJson generator and analyzer emit `OE2xxx` diagnostics. See [Diagnostics](../advanced/diagnostics.md#systemtextjson-diagnostics).

## Constraints

- The class must inherit from `OptimizedEnum<TEnum, TValue>` (OE2001).
- The class must be declared `partial` (OE2002).
- Only one `[OptimizedEnumJsonConverter]` per class (`AllowMultiple = false`).
