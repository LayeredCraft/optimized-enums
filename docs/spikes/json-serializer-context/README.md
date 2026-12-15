# Spike: native `JsonSerializerContext` support

Status: **local technical spike, not released, not pushed, no upstream issue or PR.** Branch `spike/json-context-static-abstract`.
Everything here is evidence for a go/no-go on the full implementation. Nothing in this folder is part of the shipped docs site.

| File | What it holds |
| --- | --- |
| [01-design-proposal.md](01-design-proposal.md) | The original design proposal, preserved verbatim, including experiments E0 to E5 and the maintainer decisions it asked for. |
| [02-spike-report.md](02-spike-report.md) | Owner decisions, the consolidation decision, what was built, packaging and consumer results, parity, risks, proposed API and versioning, remaining decisions. |
| [03-implementation-plan-2.0.md](03-implementation-plan-2.0.md) | **2.0.0 implementation plan** (supersedes the 1.5.0 framing): structure, CS0436 fix, breaking changes, phases, CI, warnings, release criteria, open decisions. Awaiting owner approval. |
| `tests/PackageConsumers/run-consumers.sh` (moved out of the spike in P4) | Reproduces every consumer result: packs the three packages from this checkout into a throwaway feed and builds/runs `consumers/` against them (`--aot` adds a NativeAOT publish). |
| `tests/PackageConsumers/` | The package-consumer projects (no project references). `@VERSION@` is substituted by the script. |

## Resume point

**UPDATE 2026-12-15: owner approved Option A; P2 (OE2004/OE2005), P3 (packaging, 2.0.0), P4 (CI, consumers) and P5 (docs) done locally; P6 validation complete (291/291 incl. Docker RelationalTests, consumers incl. NativeAOT osx-arm64). STOPPED at the publication gate awaiting owner decision on push/PR/publish. Nothing pushed.** The notes below are history.

**UPDATE 2026-12-14 (later): P0 (`66be06e`) and P1 (`57b8f84`) done and closed. P2 gate FAILED: STOPPED for owner decision.** A same-assembly `JsonSerializerContext` does not see a converter stamped by our generator (evidence: `consumers/gate-same-assembly-stamp`). Owner must choose the explicit-attribute alternative before P2 proceeds (options recorded in Beads `oe-o53.3` notes). Context is safe to clear. Docker/Colima was flaky: `RelationalTests` (Testcontainers Postgres) hung; run `dotnet test --solution LayeredCraft.OptimizedEnums.slnx -- --filter-not-class "*RelationalTests"` if Docker misbehaves.

Earlier state:

State (2026-12-14, after Beads setup):

- **Authorized next action:** local implementation of 2.0.0 per `03-implementation-plan-2.0.md`, starting with **P0 (`oe-o53.1`)**. Owner decisions are recorded in the epic `oe-o53` (design field) and section 12 of the plan. Do not push, open a PR, publish, or touch Jedi Duel; stop at the publication gate after P6 (`oe-o53.7`).
- Branch `spike/json-context-static-abstract`, worktree `/Users/ncipollina/source/repos/layered-craft/worktrees/optimized-enums-spike`. Main checkout `.../layered-craft/optimized-enums` is on `main` at `1a0ef5e` and holds the shared Beads store (`.beads/embeddeddolt`, untracked; the worktree has `.beads/redirect` to it).
- Commits: `c3e6e6e` spike, `0882126` consolidation/packaging, `d9ea412` 2.0 plan, then the Beads config commit.
- Beads (prefix `oe`, Dolt remote `origin` = `git+ssh://git@github.com/LayeredCraft/optimized-enums.git`, sync via `bd dolt pull` / `bd dolt push` to `refs/dolt/data`, never `--force`; `.beads/issues.jsonl` is never committed):
  epic `oe-o53`; `oe-o53.1` P0 -> `.2` P1 -> `.3` P2 -> `.4` P3 -> `.5` P4; `.6` P5 after `.3`; `.7` P6 after `.5` and `.6`.
- P2 starts with a gate: prove same-assembly `JsonSerializerContext` sees the generator-stamped converter; if not, stop and present the explicit-attribute alternative.
- To resume: `bd dolt pull`, `bd ready`, read epic `oe-o53` and `03-implementation-plan-2.0.md`, `git log --oneline main..HEAD`, `dotnet test --solution LayeredCraft.OptimizedEnums.slnx` (255 tests at `0882126`).
