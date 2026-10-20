# Local parallel build and C# tooling evidence

Implementation commit: `2b3f39168a63546f2a0730484d199b52806b92c1`.
Actual platform: Windows. Configured worker budget: 12 available logical processors.
No remote CI was dispatched for this change.

## Changes

- Acceptance workflow now has only `workflow_dispatch`; ordinary pushes and pull requests do not run it.
- `build.proj` uses SDK MSBuild project parallelism, then five independent check jobs: requirements, local documentation links, evidence indexing, historical audit and NUnit/coverage. Source comparison and reporting wait for all checks. Per-run binary logs and timestamps expose scheduling.
- Active Python build helpers were ported to C#: requirement generation/validation, multi-run evidence index, input capture/reporting, frozen audit and immutable two-version package acceptance. Generic subprocess/crash fixtures are C# too. Retired iteration writers/checkpoint mutators remain in Git history at `c5b3283`; saved historical evidence is unchanged.
- Native independent document parsing and HTML rendering use bounded .NET workers. Source/cache merge order, plugins, shared semantic resolution and final publication remain ordered. Serial/parallel tests compare bytes, warm reuse, diagnostics and old-output preservation.
- Normal builds execute no Python. Two integration tests that actually execute the optional upstream Sphinx runtime require explicit opt-in. Upstream Sphinx compatibility fixtures and bridge implementation remain separate; this is not a rewrite of Sphinx itself.

## Actual verification

Full local graph (`ba59997fda054fdebf59caa758daf47e`): clean Release compilation; **491 passed, 0 failed, 6 skipped / 497**. All five checks passed; source hashes remained unchanged. Skips: two historical-only guards, two filesystem-link privilege checks and two optional Python/Sphinx integration tests. Coverlet/ReportGenerator: **91.8% line, 77.4% branch**, including unexecuted optional bridge code in the denominator. Do not compare this as an identical coverage scope to earlier bridge-enabled runs.

After documentation refinements and the audit's single-archive optimization, final focused graph (`be2d609e26f240b5b17029eccefe9864`): **30 passed, 0 failed, 0 skipped**; all other checks and final source comparison passed. Native and test file hashes match the full run; later changes were confined to helpers/docs. Both captures identify the pre-change parent and include actual worktree file hashes. They are not mislabelled as full-suite tests executed after the commit.

`scheduling.json` records actual start/end times: five independent jobs overlapped, starting within a second in the full run. The optimized audit took about seven seconds. Timings include other running work; no general throughput/speedup guarantee is inferred. NUnit remains serialized because existing cases share process-global state.

The C# package acceptance then passed from clean committed source: baseline `2c98fc8` / `0.1.0-dev`, candidate `2b3f391` / `0.1.0-dev.1`. Both archived source trees compiled concurrently, followed by ordered A -> B -> A installation/build/preview. Installed payload bytes and immutable package hashes were verified; authored bytes were preserved, cross-version caches rebuilt and warm reuse covered all pages. `package-pair.json` contains exact hashes and per-stage evidence. The package files and full logs remain under ignored local build output. This is the controlled native schema-1 pair, not arbitrary release compatibility or graceful preview-shutdown evidence.

Full/focused reports, source captures and coverage summary are retained here. Raw TRX, coverage files, generated HTML and MSBuild binary logs remain in the named local `build/verification` directories. The live enclosing `graph.binlog` is intentionally excluded from the report's artifact hash map because MSBuild closes it only after reporting finishes.

Current commands and worker controls are documented in `docs/building.md`. Canonical StrictDoc statuses and historical checkpoint files remain unchanged.
