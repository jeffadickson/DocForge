# [Consolidated capability roadmap — GitHub #20](https://github.com/jeffadickson/DocForge/issues/20)

DocForge's product target is .NET teams publishing technical manuals and C# API references, with reliable local/offline builds and gradual Sphinx migration. This is the single consolidated feature-gap task from the 20-iteration product review. These are roadmap decisions, not claims that every competing feature should be copied.

The review fixed a separate set of correctness and reliability issues. The following capabilities remain absent or partial after those changes.

### P1 — next capability decisions

- [ ] **Project-aware API extraction — partial.** Explicit Roslyn sources/references and compiler options already work; project/solution evaluation, selected TFMs and generated-source inputs are missing. Evaluate a project-aware adapter against a library with project references, two TFMs and generated declarations. Keep explicit-file mode and disclose any build/source-generator execution. [DocFX API inputs](https://dotnet.github.io/docfx/docs/dotnet-api-docs.html)
- [ ] **Code reading ergonomics — partial.** Fences, includes, captions and static annotations exist. Add deterministic offline C#/JSON/shell highlighting, keyboard-accessible copy controls, optional line numbers/ranges and stable line links. Copy must exclude UI/line numbers. [Material code blocks](https://squidfunk.github.io/mkdocs-material/reference/code-blocks/)
- [ ] **Heading-level search — partial.** Local page search and ranking exist. Add anchor-level results, contextual excerpts, match highlighting and keyboard navigation, with offline/base-path acceptance. [Material search](https://squidfunk.github.io/mkdocs-material/setup/setting-up-site-search/)
- [ ] **Published page aliases/redirects — absent.** Define managed old-to-new page URLs, fragments and base-path behavior. Diagnose cycles, collisions and missing targets; verify bookmarks survive page moves. [Antora aliases](https://docs.antora.org/antora/latest/page/page-aliases/)

### P2 — reader and publication capabilities

- [ ] **Repository source/edit actions — partial.** Source coordinates and provenance exist; reader-facing revision/line-aware actions are missing. Map narrative, includes and C# declarations to explicitly configured repository URLs without leaking local paths. [DocFX source links](https://dotnet.github.io/docfx/docs/dotnet-api-docs.html)
- [ ] **Appearance controls and branding — partial.** Custom themes and system dark-mode CSS already exist. Add a persisted light/dark/system override and first-class branding tokens, with keyboard and contrast checks, without requiring a template fork. [Material appearance](https://squidfunk.github.io/mkdocs-material/setup/changing-the-colors/)
- [ ] **Rendered diagrams — partial.** Mermaid/Graphviz readable source fallback exists. Evaluate an explicit pinned local adapter producing deterministic SVG for HTML and books, recording tool identity and supporting offline builds. Preserve fallback when rendering is unavailable. [Quarto diagrams](https://quarto.org/docs/authoring/diagrams.html)
- [ ] **Rendered accessible math — partial.** Readable TeX fallback exists. Evaluate inline/display rendering, equation numbering/references and accessible MathML/text fallback without implicit CDN dependencies; verify HTML and EPUB output. [Quarto HTML math](https://quarto.org/docs/reference/formats/html.html)

### P3 — larger workflow investments

- [ ] **Translation lifecycle — partial.** Locale identity, scoped symbols and language links exist. Add stable message extraction/import, missing/stale translation reports, fallback rules and localized UI strings. [Sphinx internationalization](https://www.sphinx-doc.org/en/master/usage/advanced/intl.html), [Docusaurus i18n](https://docusaurus.io/docs/i18n/introduction)
- [ ] **Release-aware component orchestration — partial.** Pinned component inputs and publication variants exist. Add two-component/two-version build orchestration, explicit cross-version references, default-version rules and equivalent-page switching with documented fallback. Preserve locked inputs and explicit refresh. [Antora component versions](https://docs.antora.org/antora/latest/component-version-descriptor/), [Antora URL configuration](https://docs.antora.org/antora/latest/playbook/configure-urls/)

### Completion criteria

1. Record accept/defer/reject, rationale and phase for each item against the target audience; P1 decisions come first.
2. Add stable StrictDoc requirement IDs only for accepted scope, preserving existing IDs and Proposed acceptance status until actual gates pass.
3. Each accepted capability needs a complete user journey, offline/deployment behavior, accessibility expectations and scoped evidence.
4. Link existing correctness/release issues instead of duplicating them. Remote CI/Linux acceptance, real two-version package upgrade/rollback (#17), browser accessibility validation and external EPUB conformance remain separate gates.
5. Do not add blogs, comments/analytics, a React application runtime, notebooks or academic citation workflows without demonstrated user need.

Sources were reviewed against the current implementation; partial capabilities above should be extended rather than represented as missing wholesale. AI-assisted reviewer scores are judgments, not independent human endorsements or competitor-parity certification.
