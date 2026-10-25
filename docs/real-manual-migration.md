# Full pinned-manual migration

The MIT-licensed sphinx-notfound-page 1.1.0 manual is retained as 24 exact-byte fixtures at revision `97515fa3a23ed287889eb172721e9504063d4309`. The full native adaptation contains all eight authored pages and all three generated AutoAPI pages. The earlier four-page subset remains historical, separate evidence.

## Reproduce

From the repository root with the pinned .NET SDK:

```text
dotnet run --project tools/DocForge.ManualMigration -c Release -- . build/manual-UNIQUE
```

The destination must not exist. The tool checks original hashes and the saved AutoAPI snapshot, materializes the manual, builds it, and checks versioned expectations. Native execution needs no Python. Ordinary subsequent DocForge builds also enforce a pinned component digest for the Python source modules, preventing a changed module from silently reusing stale API documentation.

The optional independent reference requires a prepared Python environment and wheelhouse:

```text
dotnet run --project tools/DocForge.ManualMigration -c Release -- . build/reference-UNIQUE ABSOLUTE-PYTHON ABSOLUTE-WHEELHOUSE
```

Install the exact versions in [reference-requirements.txt](../examples/migration-notfound/reference-requirements.txt), retaining downloaded wheels for every installed distribution, including the environment's pip version. Python is required only for this actual Sphinx workflow. The bridge verifies installed `notfound` module bytes against the pinned source, creates an artifact-backed lock, and captures the external AutoAPI source root. Each run retains its interpreter/package fingerprints, wheel hashes, original log and separate Sphinx semantic receipt.

## Explicit adaptations

- All original prose, examples, screenshots and API docstrings remain. All original source fixture bytes remain unchanged.
- The complete Sphinx-AutoAPI 3.8.1 generated RST snapshot is retained with hashes. The C# adapter converts summary links, data/exception directives, fully qualified methods and parameter fields into the supported native dialect. This is a frozen migration of the pinned version, not a Python parser or automatic regeneration of arbitrary AutoAPI projects.
- Project replacements supply six upstream emoji substitutions. The local LICENSE badge target is published; HTTP(S) badge images remain remote. Standalone and footnote URLs receive explicit link syntax, preserving underscores.
- Native theme controls provide navigation, search, reading order and expandable alternative-content panels. The two comparison-tab titles use plain text. This does not claim RTD-theme visual identity or execution of its JavaScript/Jinja templates.
- Native `/en/latest/` URLs preserve resources and navigation when the authored 404 page is served at a nested missing URL. Explicit `:nosearch:` metadata mirrors the extension's exclusion of that page from search. The other ten pages remain searchable. Automatic fallback generation without `404.rst` is outside this manual's acceptance scope.
- The reference runs the original runtime extensions and RTD theme. Its only configuration adaptation publishes the existing local LICENSE target. Standard Sphinx mode succeeds without warnings; separately recorded nitpicky mode reports ten unresolved external Python type references. Standard success is not a claim of nitpicky success.

## Acceptance contract

Separate [native](../examples/migration-notfound/expected-native.json) and [Sphinx](../examples/migration-notfound/expected-sphinx.json) manifests cover pages, targets, references, navigation, assets and diagnostic policy. No omission allowances are used. Native has eleven content pages; Sphinx additionally generates its two indexes and search page. The bridge's generic semantic receipt has empty navigation, so the manual-specific DOM gate independently checks sidebar order and API child navigation.

Additional checks compare complete reference prose, code blocks with significant whitespace preserved, API signatures/parameters/types/values, exact original local asset bytes, rendered links/anchors, native search exclusion and resource resolution from a nested 404 URL. Negative cases delete or corrupt pages, images, symbols, prose, code, indentation, parameters and navigation. Warm native output is byte-identical. Failed native/strict-reference builds preserve the previous publication.

`FullManualMigrationCases` is part of NUnit. The reference case requires explicit `DOCFORGE_MANUAL_BRIDGE=1`, `DOCFORGE_MANUAL_PYTHON` and `DOCFORGE_MANUAL_WHEELS`. Without opt-in, it reports a skip rather than treating native success as bridge evidence. `Closure018_A_CompletePinnedNativeManual` and `Closure018_B_IndependentPinnedSphinxReference` are the bound DOC-018 closure cases.

[Full Windows and Ubuntu evidence](../iterations/runs/full-manual-20261024/README.md) binds clean code candidate `82dd61626d6aea4009dbbdec557e234f7dca5221`. Windows passed 759 tests with five explicit skips; Ubuntu passed 762 with two historical-only skips. Both ran the optional bridge tests. Native Core/CLI coverage was 97.0% lines on both, with 81.5% Windows and 82.0% Linux branches. Final clause review and the closure guard passed; canonical DOC-018 is Verified. The other 124 requirements remain Proposed. This migration does not close arbitrary released-version compatibility, general Sphinx extension hosting, browser validation or EPUB reading-system acceptance.