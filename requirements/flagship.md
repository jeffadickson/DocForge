# DocForge Flagship Requirements Specification (EARS + ISO/IEC/IEEE 29148)

All normative statements in this specification conform to **EARS (Easy Approach to Requirements Syntax)** and **ISO/IEC/IEEE 29148 / INCOSE GtWR v4** (singular, unambiguous, verifiable, active voice, mandatory `shall`).

## Requirement Specification & Closure Auditing

### r[DF-REQ-001@v1] Native Requirement Specification & ReqForge DSSE Closure Ingestion
<!-- tags: flagship, requirements, audit -->
<!-- acceptance: NUnit FlagshipSuiteTests verify .sdoc, Markdown r[ID@vN], and reST .. req:: parsing, ReqForge DSSE base64 payload decoding, req:item: cross-linking, and _docforge/requirements-audit.json emission. -->
When `requirements` is configured in `docforge.json`, DocForge shall parse StrictDoc `.sdoc`, ReqForge Markdown, and reST requirement specifications from the captured input snapshot, merge ReqForge closure bundles or signed DSSE attestations, register `req:item:<ID>` targets, and emit `_docforge/requirements-audit.json`.

### r[DF-REQ-002@v1] Publication-Time Requirement Policy Gating
<!-- parent: DF-REQ-001 -->
<!-- tags: flagship, requirements, policy -->
<!-- acceptance: NUnit FlagshipSuiteTests confirm DOC_REQ_POLICY_TIER, DOC_REQ_STALE, and DOC_REQ_ORPHAN_TRACE block atomic publication when policy gates fail. -->
If a requirement achieves a closure tier below `requirements.minTier`, carries a staleness marker while `failOnStale` is enabled, or an API symbol references an unknown requirement identifier while `failOnOrphanTraces` is enabled, then DocForge shall emit typed error diagnostics and refuse to publish the site.

## Compiler-Grade Polyglot API Reference (C#, C++, Rust)

### r[DF-API-001@v1] Deterministic C# Project Discovery, Captured XML Includes & XPath Inheritdoc
<!-- tags: flagship, api, csharp -->
<!-- acceptance: NUnit FlagshipSuiteTests confirm SDK-style .csproj source discovery excludes obj/bin and Compile Remove entries, expands captured xmlIncludes, and evaluates opt-in inheritdoc XPath expressions. -->
Where `api.projects`, `api.xmlIncludes`, or `api.expandInheritdocPaths` is configured, DocForge shall deterministically discover C# sources without invoking MSBuild, expand only explicitly captured XML include files, and evaluate `<inheritdoc path="..."/>` XPath selections with DTD processing prohibited.

### r[DF-API-002@v1] Native Doxygen XML Polyglot API Extraction
<!-- tags: flagship, api, cpp -->
<!-- acceptance: NUnit FlagshipSuiteTests confirm Doxygen XML compounds/members, parameter tables, cpp:* xref resolution, and @satisfies/@req[...] requirement linking. -->
Where `doxygen.xmlDirectory` is configured, DocForge shall parse captured Doxygen XML files with DTD processing prohibited, emit a native API reference page with parameter tables and `cpp:*` symbols, and link embedded `@satisfies` or `@req[...]` requirement traces into the requirements audit.

### r[DF-API-003@v1] Native Rustdoc JSON API Extraction & Polyglot Cross-Linking
<!-- tags: flagship, api, rust -->
<!-- acceptance: NUnit FlagshipSuiteTests confirm rustdoc JSON extraction of functions, traits, generics, deprecations, sourceBaseUrl links, rust:* xref resolution, and live ReqForge closure badges across Rust, C++, and C#. -->
Where `rustdoc.files` is configured, DocForge shall parse captured `rustdoc` JSON outputs, render public Rust item signatures, deprecation notices, and source links, register `rust:*` cross-reference symbols, and merge Rust requirement traces into the unified requirements audit register.

## Agentic-Era Documentation & Zero-Server Retrieval

### r[DF-AGT-001@v1] Deterministic Agent Corpus, Markdown Mirrors, RAG Shards & Knowledge Graph
<!-- tags: flagship, agentic -->
<!-- acceptance: NUnit FlagshipSuiteTests verify deterministic llms.txt, llms-full.txt, per-page _docforge/md/*.md mirrors with HTML alternate links, content-addressed agent-chunks.jsonl, and typed knowledge-graph.json edges. -->
While `agentDocs.enabled` is true, DocForge shall deterministically emit `_docforge/llms.txt`, `_docforge/llms-full.txt`, `_docforge/agent-index.json`, per-page Markdown mirrors (`_docforge/md/*.md`) advertised via `<link rel="alternate" type="text/markdown">`, content-addressed heading-aware `_docforge/agent-chunks.jsonl` shards, and `_docforge/knowledge-graph.json`.

### r[DF-AGT-002@v1] Zero-Server Token-Budgeted Agent Context Retrieval (`docforge query`)
<!-- parent: DF-AGT-001 -->
<!-- tags: flagship, agentic, cli -->
<!-- acceptance: NUnit FlagshipSuiteTests confirm docforge query filters by --req, --symbol, and --term strictly within --max-tokens and returns 1-hop knowledge-graph neighbors in JSON. -->
When invoked with `docforge query` and `--term`, `--req`, or `--symbol`, DocForge shall read `_docforge/agent-chunks.jsonl` and `_docforge/knowledge-graph.json` without rebuilding the site and return ranked context shards packed within `--max-tokens` together with connected knowledge-graph neighbors.

### r[DF-AGT-003@v1] Unified Build & Requirements Audit Command (`docforge audit`)
<!-- parent: DF-REQ-001 -->
<!-- tags: flagship, agentic, audit, cli -->
<!-- acceptance: NUnit FlagshipSuiteTests confirm docforge audit --diagnostics json --output writes structured API coverage, requirements closure, chunk/graph counts, and token metrics with exit code 0 on pass. -->
When invoked with `docforge audit`, DocForge shall execute a full transactional build and emit a deterministic JSON audit report containing API XML documentation coverage, requirements closure distribution, agent corpus metrics, and policy pass/fail exit codes.

## Flagship Human Reading Experience

### r[DF-UI-001@v1] Three-Column Responsive Theme, Build-Time Syntax Highlighting, Mermaid & MathML
<!-- tags: flagship, ui -->
<!-- acceptance: NUnit FlagshipSuiteTests confirm 3-column df-shell/df-toc markup, build-time tok-kw/tok-cmt syntax highlighting, Mermaid figure wrappers, and native HTML5 <math> MathML rendering without external CDNs. -->
DocForge shall render native HTML pages using a responsive three-column layout with an "On this page" table of contents, deterministic build-time syntax highlighting, semantic Mermaid diagram containers, and zero-CDN native HTML5 MathML (`<math>`) for display math blocks.
