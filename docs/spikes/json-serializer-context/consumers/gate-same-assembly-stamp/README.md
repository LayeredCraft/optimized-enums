# P2 gate: does a same-assembly JsonSerializerContext see a generator-stamped converter?

Result (2026-12-14, packed 2.0.0 packages, net10.0, SDK 11.0.100): **No.** `[OptimizedEnumJsonConverter]` on `Status` stamps
`[JsonConverter(...)]` via the generator's partial, but the System.Text.Json source generator running in the same compilation
cannot see another generator's output, so `Ctx.Default.Holder` falls back to `ObjectDefaultConverter` and `Deserialize` throws
`JsonException: The JSON value could not be converted to Status` at runtime. The build emits no warning.

Not run by `run-consumers.sh` (it is a known-failing proof). Reproduce: pack the Generator and SystemTextJson.Package projects to a
local feed, substitute `@VERSION@`, `dotnet run`.
