# Spike: native `JsonSerializerContext` support

Status: **local technical spike, not released, not pushed, no upstream issue or PR.** Branch `spike/json-context-static-abstract`.
Everything here is evidence for a go/no-go on the full implementation. Nothing in this folder is part of the shipped docs site.

| File | What it holds |
| --- | --- |
| [01-design-proposal.md](01-design-proposal.md) | The original design proposal, preserved verbatim, including experiments E0 to E5 and the maintainer decisions it asked for. |
| [02-spike-report.md](02-spike-report.md) | Owner decisions, the consolidation decision, what was built, packaging and consumer results, parity, risks, proposed API and versioning, remaining decisions. |
| [run-consumers.sh](run-consumers.sh) | Reproduces every consumer result: packs the three packages from this checkout into a throwaway feed and builds/runs `consumers/` against them (`--aot` adds a NativeAOT publish). |
| [consumers/](consumers) | The package-consumer projects (no project references). `@VERSION@` is substituted by the script. |

## Resume point

State when the spike was last updated (2026-12-14):

- Branch `spike/json-context-static-abstract` in worktree `.../layered-craft/worktrees/optimized-enums-spike`; the main checkout is untouched on `main` at `1a0ef5e`.
- Full solution: 255 tests passing on net10.0 and net11.0, 0 errors. `./run-consumers.sh --aot` passes from a clean temp dir (net10, net11, legacy net8/net9/netstandard2.0, NativeAOT).
- **Next step is owner review of 02-spike-report.md.** Nothing further is authorized: no push, PR, package publication, or full implementation.
- To resume: read 02-spike-report.md "Remaining decisions", then `git log --oneline main..HEAD` and `dotnet test --solution LayeredCraft.OptimizedEnums.slnx`.
- Jedi Duel is not modified by this work and needs no change until a package ships.
