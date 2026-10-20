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

The original 150-pass run and its commit schedule are historical evidence in `iterations/journal.jsonl`. For current changes, run `./tools/development/verify.ps1 -Coverage` from PowerShell. It builds the current worktree, runs NUnit with Coverlet and ReportGenerator, records source hashes and restores its environment variables. It does not rewrite historical checkpoints.
