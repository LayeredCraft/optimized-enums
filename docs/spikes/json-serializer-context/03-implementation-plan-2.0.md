# OptimizedEnums 2.0.0 implementation plan

Status: **plan awaiting owner approval. Nothing implemented. Local only: no push, PR, publish, or Jedi Duel change.**
Supersedes the 1.5.0 framing in `02-spike-report.md` sections 7, 8 and 10. Basis: spike branch `spike/json-context-static-abstract` at `0882126`.

## 1. Owner decisions in force

- Release is **2.0.0 (major)**. .NET 8/9 support is intentionally dropped; supported consumer frameworks are **net10.0 and net11.0**.
- Three NuGet identities stay: `LayeredCraft.OptimizedEnums`, `LayeredCraft.OptimizedEnums.SystemTextJson`, `LayeredCraft.OptimizedEnums.EFCore`.
- One consolidated generator project (kept). Deliberate breaking changes allowed for consolidation, API cleanup, attribute visibility and JSON converter integration.
- Eliminate CS0436 at its source, not with consumer workarounds. Keep JsonSerializerContext support, strict converters, NativeAOT.
- Not authorized: push, PR, publish, Jedi Duel changes.

## 2. Recommended structure

| Project | TFM | Role | Ships as |
| --- | --- | --- | --- |
| `LayeredCraft.OptimizedEnums` | `net10.0` only | Runtime: `OptimizedEnum<,>`, `OptimizedEnum<>`, `OptimizedEnumIndexAttribute`, `IOptimizedEnumLookup<,>` (no `#if`) | `lib/net10.0` of the core package |
| `LayeredCraft.OptimizedEnums.Generator` | `netstandard2.0` (Roslyn requirement, not a consumer TFM) | All generators, `GeneratorFlavor` build per package | `analyzers/dotnet/cs` of each package |
| `LayeredCraft.OptimizedEnums.SystemTextJson` | `net10.0`, `IsAotCompatible` | Shared converters **plus the public `[OptimizedEnumJsonConverter]` attribute and `OptimizedEnumJsonConverterType`** | `lib/net10.0` of the STJ package |
| `LayeredCraft.OptimizedEnums.EFCore.Runtime` (new, tiny) | `net10.0` | The public `[OptimizedEnumEfCore]` attribute (and its enum if any) | `lib/net10.0` of the EFCore package |
| `...SystemTextJson.Package`, `...EFCore` | `net10.0` | Packaging-only projects (no code) | the two packages |

Rename question (spike section 10 item 7): keep `...SystemTextJson.Package` as the packaging project name; the converters project keeps the natural name. Package IDs unchanged.

### netstandard2.0 runtime asset: remove
No value for the supported matrix. Removing it deletes: the `IOptimizedEnumLookup` `#if`, the `ImplementsLookupInterface` flag and its template branch, the netstandard2.0 snapshot variants and test, the `_._` restore placeholder, the `BuildCoreNet10` extra build, the multi-target core csproj, and the System.Text.Json 9.0.16 pin (net10+ has it inbox). The generator stays netstandard2.0 because Roslyn hosts load analyzers on that contract; that is an implementation detail, not a consumer target.
Open check (task P0-1): the core package currently packs the runtime DLL into `analyzers/` so the generator can reference it. Confirm which runtime types the generator actually uses; if only metadata-name strings, stop referencing the runtime from the generator (a net10 runtime cannot be referenced from a netstandard2.0 analyzer anyway) and drop the analyzer copy.

## 3. Fix CS0436 at the source

Cause: the attribute is injected as source (`RegisterPostInitializationOutput`) into every compilation that sees the analyzer, so an app referencing an enum assembly that also injected it sees two copies.
2.0 fix: **stop injecting.** Ship `[OptimizedEnumJsonConverter]`/`OptimizedEnumJsonConverterType` as real public types in the STJ package `lib/net10.0`, and the EF Core attribute in the EFCore package `lib/net10.0`. The generators find them by the unchanged metadata names with `ForAttributeWithMetadataName`. One definition, one assembly, no duplicate in any compilation. This also makes the `OptimizedEnumsSystemTextJsonGenerator` opt-out and `build/*.targets` unnecessary: **delete them**, and do not make anything `internal` (internal would break cross-assembly use, which was the original SYSLIB1220 trap).
Owner decision 6 ("do not make injected attributes internal yet") is answered by this: the attributes stop being injected rather than being made internal.
Evidence to produce (P1-2): same-assembly, cross-assembly and legacy-style two-assembly consumers from packed packages compile with zero CS0436 and zero SYSLIB1220.

## 4. Generated JSON converter integration (deliberate break)

Proposed 2.0 behavior of `[OptimizedEnumJsonConverter]`:
- Value kinds string/int/long/Guid and ByName: the generator emits no converter class; it stamps `[JsonConverter(typeof(Shared<TEnum>))]` on the enum via the partial. Context-compatible by default (no per-enum registration, no internal-converter SYSLIB1220), reflection-free, smaller generated code.
- Other value types: keep a generated **public** converter (generic serializer path) and report new warning `OE2004` (not AOT-safe, prefer a supported value type). Alternative for owner: make it an error. Recommendation: warning.
- Explicit `[JsonConverter(typeof(Shared<T>))]` without the attribute stays supported (spike proved it).
- Removed/changed (breaking): generated converter type names and their `internal` accessibility; `OptimizedEnumJsonConverterType` moves assembly (same namespace, source compatible, binary break for already-compiled consumers).
Parity guard: the existing generated-vs-shared parity tests become shared-vs-pre-2.0 snapshots of accepted/rejected JSON; any behavior difference is a release blocker unless listed here.

## 5. Breaking changes (1.x to 2.0) and migration

| # | Break | Migration |
| --- | --- | --- |
| 1 | net8.0/net9.0/netstandard2.0 consumers unsupported | Stay on 1.x or move to net10+ |
| 2 | Attributes are real types in package assemblies, not injected source | Rebuild; references unchanged (same namespaces). Remove any `PrivateAssets`/opt-out workaround for CS0436 |
| 3 | Generated enums always implement `IOptimizedEnumLookup<TSelf,TValue>` | Rebuild enum assemblies; no source change |
| 4 | Generated converters replaced by shared converters for string/int/long/Guid | Rebuild; JSON accepted/rejected is unchanged (parity-tested). Types referencing the old generated converter name by `typeof` must switch to the shared converter |
| 5 | `OptimizedEnumsSystemTextJsonGenerator` opt-out removed (never released in 1.x if 2.0 ships first) | n/a |
| 6 | Unsupported value types warn `OE2004` | Use a supported value type or accept the warning |
| 7 | STJ package no longer depends on System.Text.Json 9.x | Inbox on net10+ |
Deliverable: `docs/migration-2.0.md` plus changelog and README/package README updates, corrected `json-serialization.md` (AOT claims, lines 154/157), `contributing.md` (net10 runtime target, not netstandard2.0), docs site pages for the lookup interface and shared converters.

## 6. Implementation phases (each: TDD, Red observed, small commits on a new 2.0 branch from the spike)

- **P0 Cleanup and decisions.** Remove experimental scaffolding (section 7). Resolve P0-1 above. Core runtime to net10-only; delete `#if`, flag, netstandard2.0 test/snapshot variants.
- **P1 Attribute relocation.** Move STJ attribute into converters assembly, add EFCore runtime project, delete `AttributeSource` files and post-init output, regenerate snapshots (attribute snapshots disappear), CS0436/SYSLIB1220 consumer proofs.
- **P2 Converter integration.** Generator stamps shared converters; public fallback converter for other value types; `OE2004`; release-tracking entries via the existing composed files.
- **P3 Packaging.** Packaging projects to net10.0 (removes the Tasks.Extensions warning), drop `_._`, `build/*.targets`, System.Text.Json pin, extra net10 build target. Package READMEs and metadata. Version `2.0.0` in `Directory.Build.props` (currently `1.3.0`).
- **P4 CI and regression checks.** See section 8.
- **P5 Docs and migration.** See section 5.
- **P6 Release readiness review.** Independent review, packed-feed consumer pass, then owner decision on push/PR/publish.

## 7. Spike scaffolding review (what must not become production)

Remove or rework:
- `SystemTextJson.Package/build/*.targets` opt-out and the `_._` placeholder (obsolete in 2.0).
- `BuildCoreNet10` target and core multi-targeting.
- `ImplementsLookupInterface` plumbing and netstandard2.0 compile-against test.
- The `PackageReference System.Text.Json VersionOverride 9.0.16`.
- `AttributeSource` post-init injection (both generators).
- Spike docs location `docs/spikes/` stays as history; it is not part of the shipped docs site.
Keep (productionize): `GeneratorFlavor` consolidation, composed `AnalyzerReleases` target, the five shared converters, `ClassifyValueKind`, typed ByValue emission (until section 4 replaces it), `Runtime.Fixtures`/`Runtime.Tests`/`ParityTests`/`ByValueAotTests`, `AotApp`, `run-consumers.sh` and `consumers/` (retargeted to net10/net11, legacy projects deleted, restore-failure tests for net8/net9 become an "unsupported, fails clearly" check).
Review risk: `GeneratorFlavor` rewrites `IntermediateOutputPath`/`OutputPath` per flavor. It works, but `dotnet clean`, IDE design-time builds and parallel flavor builds of the same project need a stress test (P4).

## 8. CI changes

Current workflows call `LayeredCraft/devops-templates` `pr-build.yaml`/`publish-release.yml` at `@v10.8` with `dotnetVersion: 8.0.x 9.0.x 10.0.x 11.0.x`.
- Drop `8.0.x` and `9.0.x`; keep `10.0.x` and `11.0.x` (`global.json` pins an 11 preview SDK, so confirm the template honors it).
- **Validate the flavor build against the real workflows (owner item 9):** read the template steps (`dotnet restore/build/test/pack` over the solution), then dry-run the same sequence locally in a clean clone, then confirm on the first push of the 2.0 PR (needs your authorization). Risk: template runs `dotnet pack` on the solution in Release; packaging projects must produce exactly three packages and the template must not choke on packable-looking non-core flavors (`IsPackable=false` handles it).
- Add a repeatable consumer job: pack to a local feed, run `run-consumers.sh` (net10, net11, cross-assembly, plain serializer, strict read/write, no-CS0436 assertion). Needs a repo-owned workflow step or an extra workflow beside the template call (template change not required).
- Add a NativeAOT job (`--aot`) on `ubuntu-latest`; spike proved osx-arm64 only, so add linux-x64 proof.
- Keep preview publish (`publish-preview.yaml`) pointed at the same solution; verify it packs three packages.

## 9. Warnings classification (owner item 8)

| Warning | Class | Plan |
| --- | --- | --- |
| Microsoft.CSharp remap (Generator) | Pre-existing, packaging-related | Investigate removal in P3 (why the generator packs Microsoft.CSharp for Scriban); fix if no behavior risk |
| System.Threading.Tasks.Extensions conflict (STJ package project) | Caused by the spike's netstandard2.0 packaging project + STJ reference | Disappears in P3 (net10 packaging project, no STJ dependency) |
| Obsolete Testcontainers constructor (EF Core tests) | Unrelated to this work | Leave unless trivial; list in the 2.0 notes |

## 10. Compatibility risks

1. Moving attribute definitions out of injected source changes type identity; consumers with old compiled enum assemblies mixed with new converters hit a compile error until rebuilt (acceptable in a major; documented).
2. `ForAttributeWithMetadataName` finds the attribute only if the assembly is referenced; an enum assembly that uses the attribute but lacks the STJ package reference no longer compiles (it silently injected before). Better failure, but a break.
3. Analyzer-only installs: today an STJ-only install does not run the core generator (`exclude="Build,Analyzers"` on the core dependency, pre-existing). Keep and document; consider making it a clear diagnostic.
4. CI template compatibility unverified (section 8). NativeAOT proven on osx-arm64 only.
5. net11 SDK pin is a preview; floating behavior in the template is the main schedule risk.

## 11. Release-readiness criteria

1. Solution builds with zero errors and no new warnings; classified warnings resolved per section 9.
2. All tests pass on net10.0 and net11.0; snapshots updated and reviewed.
3. `dotnet pack` yields exactly the three package IDs at 2.0.0; contents inspected (no runtime copy in `analyzers/` unless P0-1 requires it).
4. Consumer suite from packed packages passes with zero CS0436/SYSLIB1220: same-assembly and cross-assembly `JsonSerializerContext`, plain `JsonSerializer`, lookups, strict read/write on net10 and net11.
5. NativeAOT publish and run, reflection disabled, `IsAotCompatible`, warnings as errors, linux-x64 and osx-arm64.
6. Parity: documented zero behavioral JSON difference between 1.x generated behavior and 2.0 shared converters, or an explicit listed exception.
7. Actual `devops-templates` workflows green on the PR.
8. Docs, migration guide, changelog, package READMEs done; independent review done.
9. Owner approves push, PR, and publication separately.

## 12. Remaining owner decisions

1. `OE2004` for unsupported value types: warning (recommended) or error?
2. Generated fallback converter for unsupported value types: keep (public, non-AOT) or drop and require a supported value type?
3. Confirm stamping shared converters from `[OptimizedEnumJsonConverter]` (recommended) versus keeping generated converters and only offering shared ones explicitly.
4. New `LayeredCraft.OptimizedEnums.EFCore.Runtime` project name (assembly ships inside the EFCore package; not a new package ID).
5. Authorization for the first push once P6 completes, to validate real CI.
