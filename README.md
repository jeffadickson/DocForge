# DocForge

DocForge is a deterministic, polyglot documentation, API reference, requirements audit, and AI-agent corpus publishing engine — built to replace **DocFX/XDoc**, **Sphinx (+ MyST + Breathe + Sphinx-Needs)**, and **Doxygen HTML** in the agentic and human era. Native Markdown, reST, StrictDoc `.sdoc`, Roslyn C# `.csproj`, Doxygen XML, and ReqForge closure bundles share semantic cross-references (`xref:`), incremental builds, 3-column HTML sites, Print HTML, EPUB, and `llms.txt` / `agent-index.json`.

## Flagship capabilities

- **Requirement Specification & Closure Auditing (`requirements`)**: Natively parses StrictDoc `.sdoc`, ReqForge Markdown, and reST `.. req::` specs; merges **ReqForge** closure bundles and signed DSSE attestations (`reqForgeBundle`); enforces `minTier`, staleness (`failOnStale`), and orphan-trace (`failOnOrphanTraces`) gates across C#, C++, and Rust; renders live `T0`–`T4` closure matrices and emits `_docforge/requirements-audit.json` plus `req:item:` Intersphinx symbols.
- **Compiler-Grade Polyglot API Reference (`api` + `doxygen` + `rustdoc`)**: Deterministic SDK-style `.csproj` discovery (`api.projects`) + Roslyn C# XDoc (`expandInheritdocPaths`, `xmlIncludes`, `sourceBaseUrl`), native **Doxygen XML** (`doxygen.xmlDirectory`) for C/C++/SystemVerilog, and native **`rustdoc` JSON** (`rustdoc.files`) for Rust — all sharing unified `xref:` resolution and live ReqForge closure badges.
- **Built for the Agentic Age (`agentDocs`, `docforge audit`, `docforge query`)**: Emits deterministic `_docforge/llms.txt` (and optional root `/llms.txt`), `_docforge/llms-full.txt`, per-page raw Markdown mirrors (`_docforge/md/*.md` + `<link rel="alternate" type="text/markdown">`), content-addressed heading-aware RAG shards (`_docforge/agent-chunks.jsonl`), and a cross-language traceability Knowledge Graph (`_docforge/knowledge-graph.json`). Run `docforge query --req/--symbol/--term --max-tokens N --diagnostics json` for zero-server, token-budgeted context retrieval. See [AGENTS.md](AGENTS.md).
- **Modern Reading Experience**: Built-in 3-column responsive layout (collapsible sidebar, center prose, sticky "On this page" TOC, dark/light toggle, `Cmd/Ctrl+K` instant search), zero-JS build-time syntax highlighting (C#, Rust, C/C++, Python, SystemVerilog, Bash, PowerShell, JSON, TOML, XML), semantic Mermaid diagrams, and native HTML5 MathML (`<math>`).
- **CI/CD & Zero-Runtime Distribution**: Drop-in 1-line GitHub Action via [action.yml](action.yml) and 5-target self-contained single-file release workflow ([.github/workflows/release.yml](.github/workflows/release.yml)).

## Try a manual

From this repository in PowerShell, build the CLI and initialize a new directory:

~~~powershell
dotnet build DocForge.slnx -c Release
$docforgeCli = (Resolve-Path build/bin/DocForge.Cli/Release/net10.0/DocForge.Cli.dll).Path
New-Item -ItemType Directory -Path build/first-manual
Push-Location build/first-manual
dotnet $docforgeCli init
dotnet $docforgeCli audit --config docforge.json --diagnostics json
dotnet $docforgeCli serve --config docforge.json --port 8800
~~~

Open `http://127.0.0.1:8800/`. Edit `docs/guide.md` to see preview rebuilds. Stop with Ctrl+C, then run `Pop-Location`. A successful build writes `_site/index.html`, `_site/guide.html`, `_site/_docforge/llms.txt`, `_site/_docforge/agent-index.json`, and local search assets. Strict diagnostics catch broken references and requirement policy gaps; failed builds retain the last published site. Choose a fresh directory if `build/first-manual` already exists.

For an installed CLI, replace `dotnet $docforgeCli` with `docforge`; [building and packaging](docs/building.md) explains local tool installation. [Native API and plugins](docs/native-api-and-plugins.md) covers explicit C# sources and [native books](docs/native-books.md) describes publishing limits. Native reST is a compatibility subset; Python extensions and Sphinx themes require the separate [bridge workflow](docs/python-bridge.md).

## Project references

- [AI Coding Agent Operating Guide (AGENTS.md)](AGENTS.md)
- [Reusable GitHub Action (action.yml)](action.yml)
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
