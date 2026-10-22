# Building DocForge

The native CLI targets .NET 10 and uses pinned Markdig 1.4.1 and AngleSharp 1.7.0 parsers. From the repository root, compile with:

~~~text
dotnet build DocForge.slnx -c Release
dotnet build/bin/DocForge.Cli/Release/net10.0/DocForge.Cli.dll --help
~~~

The CLI can initialize a two-page project, build a static HTML site, and serve a local preview. Build accepts --config and --strict; --diagnostics json reserves stdout for structured results. Preview emits NDJSON lifecycle events in JSON mode.

To create a local tool package after compiling:

~~~text
dotnet pack src/DocForge.Cli/DocForge.Cli.csproj -c Release -o build/packages
dotnet tool install --tool-path build/tools --add-source build/packages DocForge.Cli --version 0.1.0-dev.1
~~~

Native mode does not launch Python or Node. The optional Sphinx 9.1.0 bridge uses an explicitly supplied interpreter and artifact-backed environment lock. Local scheduled checkpoints 50, 100 and 150 have passed; exact outcomes and platform limits are recorded in iterations/checkpoints/.

The original 150-pass run and its commit schedule are historical evidence in `iterations/journal.jsonl`. Current build automation and checks are C# on the pinned .NET SDK. No Python, Node, Make or Ninja installation is needed. GitHub acceptance is manual-only (`workflow_dispatch`); commits and pull requests do not trigger it.

## Local parallel verification

~~~powershell
dotnet tool restore
./tools/development/verify.ps1 -Coverage
# Choose a smaller worker budget when sharing the machine:
./tools/development/verify.ps1 -Coverage -Jobs 4
~~~

The wrapper only supplies arguments and a unique evidence directory. MSBuild owns the dependency graph in `build.proj`: compile projects with `-m`, capture source inputs, then schedule requirements, documentation links, evidence indexing, the frozen historical audit and NUnit as independent jobs. After all succeed, compare source hashes and write the verification report. Coverlet and ReportGenerator remain in the NUnit branch. Native builds and helper checks use C#; Python bridge integration tests are explicitly skipped unless `DOCFORGE_BRIDGE_TESTS=1` and a prepared bridge environment is present.

The default worker count is the processors available to .NET (12 on the current workstation). `-Jobs 1` provides a serial fallback. NUnit tests that share process-global console/environment state remain serialized; increasing the MSBuild budget does not make those tests safe to run concurrently. No `DOTNET_PROCESSOR_COUNT` override is injected. Source snapshots, per-run outputs and output writer leases protect concurrent work. Binary logs `graph.binlog` and `compile.binlog` under `build/verification` expose the actual scheduling and timings; worker capacity alone is not a speedup measurement.

Cross-platform alternative without PowerShell:

~~~text
dotnet msbuild build.proj -t:Verify -m -p:Coverage=true
dotnet msbuild build.proj -t:Compile -m
dotnet msbuild build.proj -t:PackagePair -m
~~~

`PackagePair` requires a clean committed checkout. Its two isolated source archives compile concurrently within the worker budget, then install/upgrade/rollback remain ordered. All active helpers are available through `dotnet run --project tools/DocForge.Build -- help`. Retired iteration generators remain in Git history, not in the active toolchain. Historical evidence is never rewritten.

Each graph invocation now compiles under its unique evidence directory (`compiled/bin` and `compiled/obj`), and NUnit writes fixtures under `test-work` there. This prevents another graph's compilation or coverage instrumentation from changing loaded assemblies. Relative `ArtifactDir` values resolve against the repository root before child jobs run. Always choose a new evidence directory for verification; do not share one between concurrent invocations. Reports hash verification artifacts and exclude compiler outputs and disposable test fixtures. Raw files remain available locally.

For an explicitly bounded direct invocation, match both scheduler budgets, for example `dotnet msbuild build.proj -t:Verify -m:4 -p:Jobs=4 -p:Coverage=true`. `Jobs` accepts integers 1 through 1024; it controls nested compilation and package workers, while `-m` controls the outer MSBuild check scheduler. Native document worker settings are independent; NUnit remains serialized. Without `Coverage=true`, tests use serialized settings without enabling Coverlet. With coverage enabled, the existing collector scope and ReportGenerator remain unchanged.

The wrapper disables MSBuild node reuse; direct callers can pass `-nr:false` as well. Nested compilation disables build servers, and test subprocesses disable node reuse. On a machine with .NET installed outside the standard runtime location, set `DOTNET_ROOT` to that installation when probing installed tool apphosts (on this machine's Ubuntu WSL environment: `/usr/local/share/dotnet`). Finding `dotnet` on `PATH` alone does not establish that an installed apphost can find the runtime.

Unique graph directories deliberately do not reuse compiler intermediates across runs. Use `dotnet build DocForge.slnx -c Release` for ordinary incremental development with the default `build/bin` and `build/obj` locations. Do not run overlapping direct builds against those shared locations. `Directory.Build.props` accepts an absolute `BuildRoot` for callers needing a separate compiler workspace. Source capture still follows compilation, and source comparison/reporting still require every check to succeed.

[Build-machine validation](../iterations/runs/build-machine-20261020/README.md) records current Windows and Ubuntu WSL full graphs, controlled immutable package acceptance, failed attempts, timing comparisons and their limits. The focused measurements do not demonstrate a consistent parallel speedup.

## Native document build parallelism

`BuildEngine` parses independent documents and renders separate HTML pages with a bounded .NET worker pool, defaulting to available processors. It merges parsed pages and cache records in source order; plugin callbacks, shared symbol/link resolution, book generation and final atomic publication remain ordered. Embedders can set `MaxDegreeOfParallelism`, including 1 for a serial comparison. Diagnostics retain their stable sort order. Tests compare serial/parallel cold and warm output bytes, diagnostics and preservation of the previous publication on failure.

MSBuild is the maintained .NET compiler/project scheduler, with incremental compilation and binary logs. Make/Ninja are capable schedulers but do not replace the .NET project graph or the need to identify safe independent work. There is no objective single most capable build system for every workload; this uses the SDK's native graph rather than introducing another scheduler or a dependency on a build framework.

Verification directories are reserved by a build-lifetime exclusive lease before
compilation. Choose a fresh directory: existing compiler evidence or input captures
are preserved and refused. The lock file can remain after release; its existence
alone does not indicate an active owner. Cancellation releases the operating-system
handle; a terminated graph can leave partial evidence without a successful report.

The helper command `verify-artifacts --directory DIR` rehashes declared evidence
and the source capture without modifying it. It checks recorded byte integrity,
not provenance or authenticity. `graph.binlog` is finalized by the enclosing
MSBuild process after reporting and is excluded from the report manifest.
Reports include a sorted test-name/outcome digest for comparing equivalent scopes.
NUnit skips come from result records; the adapter can report a zero `notExecuted`
summary counter despite recorded skips. Other contradictory counters fail reporting.
Subprocess text receipts retain bounded output and explicitly mark truncation.
The PowerShell wrapper accepts iteration labels through 100000.

Focused hardening checkpoints may explicitly reuse a compiler directory only in
sequential runs. Full verification uses the default isolated compiler directory;
sharing an explicit CompileRoot across concurrent invocations is unsupported.
Acceptance remains manual-only and invokes the maintained PackagePair target.

The [100-iteration build hardening run](../iterations/runs/build-hardening-20261020/README.md)
records ten reviewed local checkpoints, full Windows and Ubuntu WSL graphs,
repeated controlled package acceptance, matching-scope timing measurements and
incremental output hashes. It distinguishes candidate code validation from the
later documentation/evidence commit and retains failed attempts and skip reasons.

The [100-iteration requirement closure run](../iterations/runs/requirements-closure-20261020/README.md) records renewed source-bound Windows/Linux full graphs at `b09828a` and controlled package acceptance at initial candidate `7d66745`. The requirements job now rejects stale or incomplete evidence for canonical Verified statuses. Follow the [bound closure workflow](requirements-workflow.md) when changing code or runtime fixtures covered by that ledger; `Compile` remains available while preparing changed source. This adds evidence guards without changing the manual-only hosted acceptance policy.

## Optional input fuzzing

The [SharpFuzz CLI harness](../tools/DocForge.Fuzz/README.md) is outside the normal build graph. Its preparation script uses a unique compiler directory and supports saved-input replay. An external AFL campaign requires a separately prepared Linux/WSL engine; seed replay alone is not coverage-guided fuzzing evidence.
