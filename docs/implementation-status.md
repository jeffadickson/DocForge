# Implementation status

Earlier 150-pass journals and their checkpoint outcomes remain intact. The evolution-20261019 run targets 300 substantive changes, with builds and local batch commits every 25 and NUnit/Coverlet/ReportGenerator every 50. Its journal records authored changes and requirement associations; checkpoint reports record actual verification outcomes.

Implemented paths include native Markdown and a documented reST subset, semantic references, inventories, themes, local search/preview, transactional publication, captured dependency caching, an explicit Sphinx 9.1.0 bridge, Roslyn source API extraction with opt-in inherited documentation, experimental managed transforms, pinned component exports, publication metadata and native print/EPUB adapters. The evolution adds selected includes with source coordinates, named links, static tabs, configuration values, project replacements, richer API markup and structured EPUB content.

A pinned, licensed upstream manual is available with exact original-byte fixtures. Selected original pages have an explicit native adaptation and separate semantic evidence. Full-manual native comparison remains open: runtime extension behavior, generated AutoAPI pages, theme behavior and unsupported substitution targets still require broader migration work. The configured Windows/Linux CI matrix does not establish results until its jobs actually run.

Windows and Ubuntu installed-package acceptance and the controlled `0.1.0-dev` -> `0.1.0-dev.1` -> `0.1.0-dev` transition passed in [run 39481193183](https://github.com/jeffadickson/DocForge/actions/runs/39481193183), source `13bcf73d597df7a0ce35dbb9237e050165673219`. Each platform passed 471 NUnit tests with zero failures and two historical-only skips, plus 13 evidence-tool tests. Package reports and immutable package files are retained in that run's artifacts. This establishes the initialized native schema-1 candidate pair only.

Other open gates include arbitrary released-version compatibility, full Sphinx compatibility, MSBuild/source-generator API evaluation, inheritdoc XPath, visual diagram/math rendering, browser/reading-system validation, broad EPUB layout fidelity and optional author example execution. Plugins and bridge code use caller permissions.

Read iterations/runs/evolution-20261019/checkpoints/300.json for the final local outcome, earlier checkpoint reports for historical attempts, and docs/development-checkpoints.md for evidence limitations. Canonical StrictDoc statuses remain Proposed pending each requirement's full specified verification.
