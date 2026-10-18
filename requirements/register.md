# DocForge requirements

Status: proposed requirements, revision 5. No implementation or acceptance tests exist yet.
The user approved a native C# engine with an optional Python bridge on 2026-10-18.
This register is a staging copy until the existing requirements tracker is identified. It does not replace that tracker.

## Tracking conventions

Each requirement has a stable ID, milestone, acceptance condition, and evidence field.
M1 is the first usable engine; M2 is Sphinx migration and bridge; M3 is API documentation; M4 is advanced publishing.
All entries initially have status Proposed, owner Unassigned, and evidence None. Approval of direction does not mean implementation is complete.
Implementation tasks and test evidence must reference these IDs. Changing a requirement preserves its ID and records the reason.

## Requirements

| ID | Milestone | Requirement | Acceptance condition |
| --- | --- | --- | --- |
| DOC-001 | M1 | Supply a native .NET CLI on Windows and Linux. | Build/serve same fixture Windows/Linux without Python/Node; test exact quickstart, explicit config from another cwd, precedence/defaults/unknown keys, help and init no-overwrite. |
| DOC-002 | M1 | Parse CommonMark Markdown with selected extensions. | Versioned fixtures cover headings, lists, tables, fenced code, links, and source locations; unsupported declared extensions are diagnosed; copyable label/page/anchor/xref/escaping/image examples have parser fixtures. |
| DOC-003 | M1 | Use one semantic document model for all frontends and builders. | M1 Markdown and synthetic semantic fixtures preserve provenance and identity; M2 equivalent Markdown/reST fixtures resolve to identical semantic targets. |
| DOC-004 | M1 | Resolve page, anchor, and symbol references. | Missing and ambiguous targets produce file and line diagnostics; strict builds fail; forward references work; qualified xref syntax and stable diagnostic codes are specified. |
| DOC-005 | M1 | Generate static HTML with navigation and local search. | Ordered navigation/title overrides/unlisted-page behavior are specified; missing navigation targets fail; order drives sidebar and previous/next; anchors and local search work. |
| DOC-006 | M1 | Supply local preview with rebuild on changes. | Preview binds loopback, reports URL/port conflicts, keeps last good output and exposes failures; correction updates site; clean and incremental outputs match. |
| DOC-007 | M1 | Track dependency changes for incremental builds. | M1 page, asset, config, navigation, and reference changes invalidate consumers; M2 adds includes and M3 plugin invalidation; unrelated pages retain cache hits. |
| DOC-008 | M1 | Provide strict diagnostics and machine readable output. | Finite JSON commands emit one envelope; serve emits versioned sequenced NDJSON ready/rebuild/shutdown events; stderr holds all logs; ordering, one-based source coordinates, warning policy and outcomes are tested. |
| DOC-009 | M1 | Support theme customization. | A theme changes templates, styles, and assets without modifying the engine; incompatible versions are rejected clearly. |
| DOC-010 | M1 | Produce deterministic output. | Two clean builds of pinned identical inputs have identical artifact hashes excluding declared volatile metadata; external inputs have provenance and content hashes, explicit lock refresh, bounded fetches, and defined warm/cold offline behavior. |
| DOC-011 | M2 | Publish explicit Sphinx compatibility coverage. | A matrix lists supported syntax, directives, roles, domains, config, themes, extensions, and exclusions against pinned Sphinx versions; native/bridge configuration applicability is documented and tested. |
| DOC-012 | M2 | Parse reStructuredText for the migration fixture. | Fixtures cover sections, inline markup, lists, tables, labels, substitutions, footnotes, and nested directive bodies; unsupported syntax is reported. |
| DOC-013 | M2 | Implement common Sphinx authoring constructs. | Tests cover toctree, include, literalinclude, admonitions, code blocks, glossary, index entries, conditional content, and cross references. |
| DOC-014 | M2 | Exchange Intersphinx symbol inventories. | Import/export objects.inv against pinned Sphinx; inventory hashes/provenance are locked; changed remote bytes fail verification; warm offline succeeds and cold offline reports missing inputs. |
| DOC-015 | M2 | Offer an optional Python bridge for migration. | Verify interpreter version and installed distributions against a lock covering Sphinx, Docutils, themes, and extensions before conf.py execution; mismatch fails; no implicit installs; native mode needs no Python. |
| DOC-016 | M2 | Make bridge execution explicit and diagnosable. | Native mode starts no Python; bridge records version fingerprint, raw exit status and engine outcome separately; strict warnings fail; mode/enabled combinations and required settings are validated before Python; native-only settings fail in bridge mode; launch error, timeout, cancellation, arbitrary logs, process-tree cleanup, and high-volume output are tested. |
| DOC-017 | M2 | Assess migration before enabling execution. | Without importing project code, report supported/unsupported/unknown findings with inspected file coverage; dynamic config, generated sources, unresolved includes, and extension-dependent content remain unknown. |
| DOC-018 | M2 | Gate migration on a real Sphinx manual. | A licensed pinned manual with conf.py, extension and included/generated content has a versioned expected manifest of pages, targets, references, navigation, assets and diagnostics; native and bridge evidence are separate; missing expected native content fails. |
| DOC-019 | M3 | Extract .NET API documentation. | XML-documentation-ID references cover overloads, generics/inheritance and missing comments; exact overload resolution/overload-group policy is specified and tested. |
| DOC-020 | M3 | Provide an extensible domain and plugin API. | M1 provides an internal versioned extension seam; M3 sample public plugin verifies deterministic registration/lifecycle order, version rejection, dependencies, and conservative invalidation. |
| DOC-021 | M4 | Support documentation versions and locales. | Version and locale routing, fallback, canonical links, and search scope pass fixture tests without cross-version reference leakage. |
| DOC-022 | M4 | Assemble independently versioned repositories. | Pinned revisions and input content hashes compose into one site; duplicate routes/symbols fail; explicit refresh never silently updates a lock; offline behavior is tested. |
| DOC-023 | M4 | Supply print/PDF and EPUB output adapters. | A book fixture preserves chapter order, numbered references, images, code, and links; external renderer dependencies are documented. |
| DOC-024 | M4 | Support rich content and optional execution. | Tabs, annotations, math, diagrams, and numbered figures have defined HTML and print behavior; executable examples require explicit opt-in. |
| DOC-025 | M1 | Preserve accessibility and portable static hosting. | Default theme supports keyboard navigation, focus visibility, landmarks, and contrast checks; site works under a non-root URL prefix. |
| DOC-026 | M1 | Verify packaging and dependency obligations. | Actual packaged artifact is installed outside checkout on clean declared Windows/Linux runtime/architecture targets; init/build/serve, assets, search under basePath, spaces/Unicode, upgrade/rollback pass without Python/Node; include hashes and license notices. |
| DOC-027 | M1 | Publish outputs transactionally. | Native and bridge builds use isolated staging and separate caches; failure, strict warnings, timeout or cancellation preserves prior artifact hashes; bridge child processes terminate; recovery/deletion leaves no stale artifacts. |
| DOC-028 | M1 | Define stable symbol and route identity. | Symbol keys include project/version/locale/domain/kind/canonical name; duplicate explicit labels, normalized route collisions, case collisions, and anchor collisions fail on Windows and Linux. |

| DOC-029 | M1 | Serialize build writers and prevent mixed inputs. | Canonical output/cache writer locks prevent races; input changes before publish cause defined retry/failure; lock cancellation/recovery preserves valid site and cache; include tests added M2. |
| DOC-030 | M1 | Enforce canonical filesystem boundaries. | Source/output/cache roots are validated after resolving symlinks/junctions; traversal, unsafe cleanup, overlapping roots and reserved output names fail; permitted external inputs are hashed dependencies; unrelated files survive. |

## Manual acceptance fixture

The two-page example in docs/developer-manual.md is the proposed acceptance fixture for DOC-001, DOC-002, DOC-004, DOC-005, DOC-025 and DOC-028. After implementation, follow it from a clean installed package on Windows and Linux. Both pages, semantic links, assets and navigation must work under /manual/. Record its source revision, package version, environment and test result in requirement evidence. This specification review does not constitute a passing fixture run.

## Feature sources

Survey sources are design inputs, not claims of implementation or full parity.

- Sphinx semantic authoring and builders: https://www.sphinx-doc.org/en/master/usage/restructuredtext/index.html and https://www.sphinx-doc.org/en/master/usage/builders/index.html
- Sphinx extension lifecycle: https://www.sphinx-doc.org/en/master/development/index.html
- Intersphinx inventories: https://www.sphinx-doc.org/en/master/usage/extensions/intersphinx.html
- Python autodoc imports modules: https://www.sphinx-doc.org/en/master/usage/extensions/autodoc.html
- DocFX .NET extraction: https://dotnet.github.io/docfx/docs/dotnet-api-docs.html
- Material authoring components: https://squidfunk.github.io/mkdocs-material/reference/
- Docusaurus versions and localization: https://docusaurus.io/docs/versioning and https://docusaurus.io/docs/i18n/introduction
- Antora components: https://docs.antora.org/antora/latest/component-version/
- Starlight defaults: https://starlight.astro.build/
- VitePress authoring and preview: https://vitepress.dev/guide/what-is-vitepress
- Quarto book references: https://quarto.org/docs/books/book-crossrefs.html
- mdBook book structure: https://rust-lang.github.io/mdBook/
- Doxygen language documentation: https://www.doxygen.nl/manual/index.html
- Pandoc output formats: https://pandoc.org/
- Markdig Markdown implementation candidate: https://github.com/xoofx/markdig
