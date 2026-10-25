# DocForge handoff

Before **every commit**, update this file with the actual state, checks, remaining work and next commands. This is a standing user instruction. Read the current checkout and preserve local changes; do not reset to an earlier handoff commit.

## Current task

Complete the pinned full upstream-manual Sphinx migration. Work is on `main`. Initial migration candidate `da30bba5bce6f90818ddfbdbaa534c4c4e4d40fd` follows handoff `8775412`. This commit repairs Linux virtual-environment alias handling; use `git log -1` for the exact repaired candidate. Read `docs/real-manual-migration.md`, `docs/building.md`, `docs/requirements-workflow.md`, and the current diff first. The canonical requirement source is `requirements/docforge.sdoc`; close only requirements supported by their exact acceptance evidence.

The migration tool is `tools/DocForge.ManualMigration`. It materializes the 24 exact original files at upstream revision `97515fa3a23ed287889eb172721e9504063d4309`, preserves all eight authored pages, and adapts all three frozen AutoAPI pages. Native builds use no Python. A pinned component digest rejects changes to the Python inputs during ordinary rebuilds. Native theme controls and root-relative 404 resources are explicit adaptations, not execution of Python extensions or visual equivalence to the RTD theme.

## Environment and commands

Use C#/F# for automation and PowerShell for shell/file operations. This checkout pins .NET **10.0.402**. On the current Windows machine the SDK is `../dotnet`; set `DOTNET_ROOT` to its absolute path and prepend it to `PATH`.

```powershell
dotnet tool restore
dotnet run --project tools/DocForge.ManualMigration -c Release -- . build/manual-NEW
dotnet msbuild build.proj -t:Verify -m:4 -nr:false -p:Jobs=4 -p:Coverage=true -p:ArtifactDir=build/verification/UNIQUE
```

Every output directory must be new. On Windows use a short artifact root such as `C:/Users/jeffd/Documents/Codex/dfv/UNIQUE`: a longer helper run hit the process working-directory length limit. Use `wsl --exec` with an argument array when launching Linux commands from PowerShell; default shell interpretation split filter pipes in an unsuccessful launch. Do not edit captured source while a verification graph is running. NUnit remains serialized. GitHub acceptance is manual-only; do not dispatch it. Preserve archived evidence. Package acceptance was already established for a controlled older candidate pair; this work has not changed packaging/install behavior.

Optional reference invocation adds the prepared Python executable and wheelhouse as third/fourth arguments to the migration tool. The pinned dependency list is `examples/migration-notfound/reference-requirements.txt`. Actual wheel-backed interpreter locks are generated per platform. Set `DOCFORGE_MANUAL_BRIDGE=1`, `DOCFORGE_MANUAL_PYTHON`, and `DOCFORGE_MANUAL_WHEELS` to run the full-manual reference NUnit case. Ordinary builds do not need these.

## Actual evidence and open work

Work artifacts are under `build/manual-migration-20261024`. Native eleven-page builds and the independent fourteen-page Sphinx bridge succeeded. The standard reference has no warnings; a separate nitpicky reference has ten unresolved external-type warnings. These are different policies and must remain distinct.

The first focused graph passed 22 and failed one test due to reading the DOM document's null TextContent. The second passed 27 and failed one Windows path-separator assertion. Both test defects have been repaired. Peer review also required significant code whitespace, exact asset bytes, rendered targets/references, API details, source pinning, and explicit injected-error detection. Those fixes passed the complete focused graph: 30 passed, 0 failed, 0 skipped, with Core/CLI coverage 56.3% lines and 38.1% branches in that limited scope. Receipts are in `iterations/runs/full-manual-20261024/focused`. Final peer review found no remaining blockers. The repair passed a Windows focused graph (2/2) and the actual Ubuntu full-manual focused graph (22/22), no failures/skips. Separate migration-tool coverage passed 22 tests: 100% measured lines (160/160), 83.3% branches (175/210), excluding the CLI entry point and compiler-generated code. Two deliberate Core mutations were detected at da30bba; those Core files are unchanged by this repair. Final full graphs remain pending.

Next: run full Windows and Ubuntu WSL NUnit/Coverlet/ReportGenerator graphs from this clean candidate, retain raw source-bound receipts, and bind DOC-018 only if all criteria pass. The closure ledger now contains a planned DOC-018 claim but still points to the old historical source/runs; all canonical statuses remain Proposed until fresh evidence is bound. Do not weaken the closure guard. Other Sphinx compatibility and browser/EPUB gates remain separate.

WSL Ubuntu 24.04 has .NET 10.0.402 at `/usr/local/share/dotnet` and Python 3.12.3. A reference environment is prepared under `/home/jeffd/docforge-manual-20261024`. Windows uses `build/manual-migration-20261024/venv` and `wheels`. Preserve the unrelated untracked `iterations/runs/input-mutations-20261021/` content. Optional fuzz tooling was removed at the user's request; do not restore it or claim a completed fuzz campaign.

Initial da30bba full attempts were cancelled after Linux exposed duplicate lib/lib64 module paths. The repair verifies every visible copy rather than requiring exactly one path. Ubuntu's patched pip payload also failed wheel provenance; both environments now use the official pip 26.2.1 wheel. Preserve cancelled/failed logs. The older 200-cycle campaign remains at 40 recorded cycles; this migration does not claim that campaign complete.
