# P2 gate: same-assembly JsonSerializerContext and a generator-stamped converter

Result (2026-12-14, packed 2.0.0 packages, net10.0, SDK 11.0.100): a same-assembly `JsonSerializerContext` does not see a
converter stamped by our generator (generators cannot see each other's output), so `Ctx.Default.Holder` falls back to
`ObjectDefaultConverter` and `Deserialize` throws `JsonException` at runtime.

Owner decision 2026-12-15 (Option A): keep stamping for plain `JsonSerializer` and cross-assembly use; same-assembly contexts
require an explicit `[JsonConverter(typeof(OptimizedEnum...JsonConverter<T>))]` (see `../same-assembly-explicit`), and the
analyzer warning **OE2005** now fires on this project's build. `run-consumers.sh` asserts that: this project must build with
OE2005 and must still fail at runtime, which is the reason the warning exists.
