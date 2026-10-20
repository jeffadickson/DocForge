# DocForge

DocForge builds technical manuals and C# API references into a searchable static site. Native Markdown and a documented reST subset share references, navigation, incremental builds, print HTML and EPUB. Native builds need .NET 10; the optional Sphinx bridge uses an explicitly locked Python environment.

## Try a manual

From this repository in PowerShell, build the CLI and initialize a new directory:

~~~powershell
dotnet build DocForge.slnx -c Release
$docforgeCli = (Resolve-Path build/bin/DocForge.Cli/Release/net10.0/DocForge.Cli.dll).Path
New-Item -ItemType Directory -Path build/first-manual
Push-Location build/first-manual
dotnet $docforgeCli init
dotnet $docforgeCli build --config docforge.json --diagnostics json
dotnet $docforgeCli serve --config docforge.json --port 8800
~~~

Open `http://127.0.0.1:8800/`. Edit `docs/guide.md` to see preview rebuilds. Stop with Ctrl+C, then run `Pop-Location`. A successful build writes `_site/index.html`, `_site/guide.html`, and local search assets. Strict diagnostics catch broken references; failed builds retain the last published site. Choose a fresh directory if `build/first-manual` already exists.

For an installed CLI, replace `dotnet $docforgeCli` with `docforge`; [building and packaging](docs/building.md) explains local tool installation. [Native API and plugins](docs/native-api-and-plugins.md) covers explicit C# sources and [native books](docs/native-books.md) describes publishing limits. Native reST is a compatibility subset; Python extensions and Sphinx themes require the separate [bridge workflow](docs/python-bridge.md).

## Project references

- [Build and package the native CLI](docs/building.md)
- [Canonical StrictDoc requirements](requirements/docforge.sdoc)
- [Generated requirements register](requirements/register.md)
- [Structured requirements view](requirements/requirements.json)
- [Developer manual](docs/developer-manual.md)
- [Manual requirements traceability](docs/requirements-traceability.md)
- [Requirements editing and validation](docs/requirements-workflow.md)
- [Documentation builder survey sources](docs/documentation-builder-sources.md)
- [Five design review rounds](docs/review-history.md)

The tracker contains 125 requirements: 30 capability parents and 95 manual-derived refinements. UIDs remain stable. Requirement assignments in the development journal do not by themselves establish acceptance.

The implementation run completed 150 passes with two requirement assignments per pass and tests at checkpoints 50, 100 and 150. See [implementation scope and remaining gates](docs/implementation-status.md), [checkpoint evidence](iterations/checkpoints/150.json), and [the iteration journal](iterations/journal.jsonl). Fixture evidence does not imply full Sphinx compatibility or verification of every requirement.

## Native evolution examples

The release manual in `examples/release-manual` demonstrates native reST substitutions, version notices, static tab alternatives, configuration values, code labels, index pairs, print output and EPUB. Build with an explicit `--config` pointing to that directory's docforge.json.

See docs/native-rest-content.md, docs/native-books.md and docs/real-manual-migration.md for supported behavior and limits. The pinned real-manual subset has explicit adaptations; full Sphinx parity and cross-platform acceptance are separate gates.

The completed 300-pass evolution run used builds and local batch commits every 25 changes and NUnit, Coverlet and ReportGenerator every 50. Those historical schedules are retained in their run records. Current changes use independent verification through `tools/development/verify.ps1 -Coverage`; [current product review](iterations/runs/product-review-20261020/README.md) tracks the 20-iteration improvement run.
