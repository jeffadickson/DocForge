# Implementation status

Earlier 150-pass journals and their checkpoint outcomes remain intact. The evolution-20261019 run targets 300 substantive changes, with builds and local batch commits every 25 and NUnit/Coverlet/ReportGenerator every 50. Its journal records authored changes and requirement associations; checkpoint reports record actual verification outcomes.

Implemented paths include native Markdown and a documented reST subset, semantic references, inventories, themes, local search/preview, transactional publication, captured dependency caching, an explicit Sphinx 9.1.0 bridge, Roslyn source API extraction with opt-in inherited documentation, experimental managed transforms, pinned component exports, publication metadata and native print/EPUB adapters. The evolution adds selected includes with source coordinates, named links, static tabs, configuration values, project replacements, richer API markup and structured EPUB content.

A pinned, licensed upstream manual is available with exact original-byte fixtures. Selected original pages have an explicit native adaptation and separate semantic evidence. Full-manual native comparison remains open: runtime extension behavior, generated AutoAPI pages, theme behavior and unsupported substitution targets still require broader migration work. The configured Windows/Linux CI matrix does not establish results until its jobs actually run.

Other open gates include remote Linux installed-package acceptance, multi-release upgrade/rollback, full Sphinx compatibility, MSBuild/source-generator API evaluation, inheritdoc XPath, visual diagram/math rendering, broad EPUB layout fidelity and optional author example execution. Plugins and bridge code use caller permissions.

Read iterations/runs/evolution-20261019/checkpoints/300.json for the final local outcome, earlier checkpoint reports for historical attempts, and docs/development-checkpoints.md for evidence limitations. Canonical StrictDoc statuses remain Proposed pending each requirement's full specified verification.
