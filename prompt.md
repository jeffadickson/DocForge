# DocForge handoff

**Before every commit, update this file** with the actual state, evidence and next steps. This is a standing user instruction. Read the actual checkout and preserve local changes before updating it. Do not reset to an old handoff or rewrite archived evidence. Use a full Git clone: the audit and closure guards need historical commits.

## Current outcome

The full pinned upstream-manual migration is complete. Code candidate **82dd61626d6aea4009dbbdec557e234f7dca5221** follows initial migration commit `da30bba`. This metadata commit records final evidence and closes **DOC-018 only**; the other 124 requirements remain Proposed. Use `git log -1` for the metadata commit's identity and `git status -sb` to check remote synchronization rather than assuming it from this file.

Read first: `docs/real-manual-migration.md`, `iterations/runs/full-manual-20261024/README.md`, `docs/building.md`, `docs/implementation-status.md`, `docs/requirements-workflow.md`, and canonical `requirements/docforge.sdoc`.

The C# tool in `tools/DocForge.ManualMigration` verifies/materializes all 24 original files at upstream revision `97515fa3a23ed287889eb172721e9504063d4309`. Native output has all eight authored pages and all three frozen AutoAPI pages; separate actual Sphinx output has fourteen pages including indexes/search. Native builds require no Python. Pinned component hashes reject changed Python inputs during ordinary rebuilds. Theme controls, substitutions and 404 resources/search behavior are explicit native adaptations. This does not establish arbitrary Python extension/version compatibility or RTD visual identity.

## Verified evidence

Both full graphs ran at the exact code candidate above, with both optional Sphinx test groups enabled:

- Windows: **759 passed, 0 failed, 5 skipped**; Core/CLI coverage **97.0% lines, 81.5% branches**.
- Ubuntu 24.04 WSL: **762 passed, 0 failed, 2 skipped**; Core/CLI coverage **97.0% lines, 82.0% branches**.
- Skips: two historical-run guards on both; three filesystem-link privilege cases on Windows. No Sphinx skips.
- All graph jobs, source checks, reporting and full artifact-integrity checks passed. Bound closure and requirement checks pass on Windows and Linux.
- Separate migration-tool coverage: **100% measured lines (160/160), 83.3% branches (175/210)**, 22 passing tests; CLI entry point/compiler-generated code excluded.
- Two targeted code mutations were detected at `da30bba`; the affected Core files are unchanged at `82dd616`. Randomized link seed: **18024**. No new fuzz campaign is claimed.

Raw selected receipts and exact hashes are in `iterations/runs/full-manual-20261024`. Complete local artifact directories are:

- `C:/Users/jeffd/Documents/Codex/df-manual-final-82dd616/build/verification/full-windows-82dd616`
- `/home/jeffd/docforge-manual-20261024/repo/build/verification/full-linux-82dd616`

The initial full attempts were cancelled after Linux revealed `lib64` aliases; the repair verifies all matching copies and rejects mismatches. Other failed attempts, scope differences and review repairs remain documented. The standard reference has no warnings; the separately recorded nitpicky baseline has ten unresolved external-type warnings. Do not conflate those policies or compare differing coverage scopes directly.

## Reproduce or continue

Use C#/F# automation and PowerShell/native file operations. The pinned SDK is **.NET 10.0.402**. On this Windows build machine, the SDK is `../dotnet` relative to the primary checkout; set `DOTNET_ROOT` and prepend it to `PATH`. WSL uses `/usr/local/share/dotnet`.

```powershell
dotnet tool restore
dotnet run --project tools/DocForge.ManualMigration -c Release -- . build/manual-UNIQUE
dotnet msbuild build.proj -t:Verify -m:4 -nr:false -p:Jobs=4 -p:Coverage=true -p:ArtifactDir=C:/Users/jeffd/Documents/Codex/dfv/UNIQUE
```

Use a new directory every time. Short Windows artifact roots avoid the observed process working-directory length limit. Do not edit a checkout while its verification graph captures it. NUnit remains serialized. When launching Linux from PowerShell, use `wsl --exec` and an argument array; default shell interpretation previously split filter pipes.

Optional reference invocation adds the prepared Python executable and wheelhouse as the third/fourth arguments to the migration tool. Install exact `examples/migration-notfound/reference-requirements.txt` versions from retained wheels for the host Python/OS; pip 26.2.1 must also come from its official wheel. Environment locks are platform-specific. Set `DOCFORGE_MANUAL_BRIDGE=1`, `DOCFORGE_MANUAL_PYTHON` and `DOCFORGE_MANUAL_WHEELS` for the full-manual NUnit case. Set `DOCFORGE_BRIDGE_TESTS=1` and prepare `build/sphinx-venv` plus `build/sphinx-wheels` for the older optional integrations. Ordinary native builds do not require these.

Current prepared environments:

- Primary Windows checkout: `build/manual-migration-20261024/venv` and `wheels`.
- Linux: `/home/jeffd/docforge-manual-20261024/venv` and `wheels`.
- Windows acceptance clone: `C:/Users/jeffd/Documents/Codex/df-manual-final-82dd616`.
- Linux acceptance clone: `/home/jeffd/docforge-manual-20261024/repo`; its pre-update validation edits were preserved in a stash and are already incorporated in `82dd616`.

GitHub acceptance remains **workflow_dispatch only**; do not dispatch it unless asked. Packaging/install behavior did not change here. The controlled older Windows/Linux package gate is established for its recorded pair; do not describe it as unimplemented or claim a new package run.

Changes to the ledger's shared code scope invalidate closure bindings: reopen Verified claims before substantive code edits, verify a new committed candidate on both platforms, and reclose only after exact clause review. Preserve source digests and skip reasons. Do not weaken the guard or change canonical statuses based solely on aggregate totals.

Next product priorities remain arbitrary released-version compatibility, broader Sphinx/AutoAPI/runtime/theme migration, MSBuild/source-generator API evaluation, inheritdoc XPath, real diagram/math rendering, and browser/EPUB reading-system validation. The older 200-cycle coverage campaign remains at 40 recorded cycles; this manual migration does not claim that campaign complete. Preserve unrelated untracked `iterations/runs/input-mutations-20261021/`. Optional fuzz tooling was removed at the user's request; do not restore it without a new request.