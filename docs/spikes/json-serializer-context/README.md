# Spike: native `JsonSerializerContext` support

Status: **local technical spike, not released, not pushed, no upstream issue or PR.** Branch `spike/json-context-static-abstract`.
Everything here is evidence for a go/no-go on the full implementation. Nothing in this folder is part of the shipped docs site.

| File | What it holds |
| --- | --- |
| [01-design-proposal.md](01-design-proposal.md) | The original design proposal, preserved verbatim, including experiments E0 to E5 and the maintainer decisions it asked for. |
| [02-spike-report.md](02-spike-report.md) | Owner decisions, the consolidation decision, what was built, packaging and consumer results, parity, risks, proposed API and versioning, remaining decisions. |
| [03-implementation-plan-2.0.md](03-implementation-plan-2.0.md) | **2.0.0 implementation plan** (supersedes the 1.5.0 framing): structure, CS0436 fix, breaking changes, phases, CI, warnings, release criteria, open decisions. Awaiting owner approval. |
| [run-consumers.sh](run-consumers.sh) | Reproduces every consumer result: packs the three packages from this checkout into a throwaway feed and builds/runs `consumers/` against them (`--aot` adds a NativeAOT publish). |
| [consumers/](consumers) | The package-consumer projects (no project references). `@VERSION@` is substituted by the script. |

## Resume point

State (2026-12-14):

- Branch `spike/json-context-static-abstract` in worktree `.../layered-craft/worktrees/optimized-enums-spike`. Main checkout untouched on `main` at `1a0ef5e`.
- Owner accepted the spike and set direction: **2.0.0 major**, net10/net11 only, three package identities kept, consolidated generator kept, remove CS0436 at the source.
- `03-implementation-plan-2.0.md` is the plan. **Next step is owner approval of it** (open decisions in section 12). Nothing is implemented; no push, PR, publish or Jedi Duel change is authorized.
- To resume: read 03, then `git log --oneline main..HEAD` and `dotnet test --solution LayeredCraft.OptimizedEnums.slnx` (255 tests at `0882126`).
