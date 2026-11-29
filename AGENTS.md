# AGENTS.md — DocForge Operating Guide for AI Coding Agents

> **DocForge** is a deterministic, polyglot documentation, API reference, requirements audit, and agent-corpus publishing engine built to replace **DocFX/XDoc**, **Sphinx (+ MyST + Breathe + Sphinx-Needs)**, and **Doxygen HTML** in the agentic and human era.
> Always invoke `docforge` with `--diagnostics json` so stdout stays pure, deterministic JSON with exact source coordinates (`path`, `line`, `column`).

---

## 1. Golden Rules & Determinism Invariants

1. **Zero silent fallbacks**: DocForge refuses uncaptured files, undeclared plugins, network fetches during builds, and non-deterministic timestamps. Always declare inputs explicitly in `docforge.json`.
2. **Atomic publication**: Every build writes into a staging transaction and swaps atomically; a failed `--strict` build or requirement audit gate never clobbers the last good `_site/`.
3. **Never disable `--strict` or relax `requirements.minTier`** on your own initiative to silence a broken reference, missing XML doc comment, stale requirement, or orphan trace.
4. **Always pair with ReqForge for evidence truth**: DocForge ingests normative specs (`.sdoc`, Markdown, reST) and ReqForge's closure bundles or signed DSSE attestations (`requirements.reqForgeBundle`) to publish live `T0`–`T4` closure audits, never fabricating dynamic test or coverage evidence itself.
5. **Check exit codes & structured JSON**:
   - Exit `0`: Clean build and all policy/audit gates passed.
   - Exit `1` (`content-failure`): Broken `xref:`, duplicate IDs, missing nav targets, API XML errors, or requirement policy/staleness/orphan-trace failure.
   - Exit `2` (`operational-failure`): Invalid config schema, missing declared input, or IO error.

---

## 2. Standard Agent Documentation & Audit Loop

### Step 1 — Run Full Build + Audit
```bash
# Build site, verify links/API/requirements, emit llms.txt & agent-index.json
docforge audit --config docforge.json --strict --diagnostics json --output audit.json
```

Inspect `details` in stdout (or `audit.json`):
- `passed`: overall gate verdict
- `apiDocCoveragePercent`: percentage of public C# API symbols with XML documentation
- `requirements`: `{ total, t4Proven, t3Witnessed, t2Executed, t1Claimed, t0Untraced, waived, stale, orphanTraces, policyPassed, sealFormat, sealSignatures }`
- `estimatedAgentTokens`: token budget of the published corpus (`_docforge/llms-full.txt`)
- `diagnostics[]`: sorted list of exact file/line/column errors & warnings

### Step 2 — Consume Agent-Ready Corpus Artifacts & Zero-Server Queries
Every DocForge build emits deterministic, zero-HTML-noise artifacts designed specifically for AI coding agents and RAG pipelines:

| Artifact | Purpose |
| --- | --- |
| `_docforge/llms.txt` *(or root `/llms.txt`)* | Compact project map: pages (linked to `.md` mirrors), section outlines, normative requirements summary, closure status, and machine endpoints |
| `_docforge/llms-full.txt` *(or root `/llms-full.txt`)* | Single-file Markdown corpus of all pages, API signatures, and requirements (bounded by `agentDocs.maxFullTextBytes`) |
| `_docforge/md/<route>.md` | Per-page raw Markdown mirrors (with YAML metadata frontmatter + `<link rel="alternate" type="text/markdown">` in HTML `<head>`) |
| `_docforge/agent-chunks.jsonl` | Content-addressed (SHA-256) heading-aware RAG/context NDJSON shards with exact source file/line coordinates, breadcrumbs, symbols, and requirement IDs |
| `_docforge/knowledge-graph.json` | Typed cross-language dependency & traceability graph (`nodes`: `page`/`requirement`/`symbol`; `edges`: `parent_of`, `implements`, `verifies`, `proves`, `defined_on`, `links_to`) |
| `_docforge/agent-index.json` | Structured site index: pages, headings, token counts, cross-language symbols, and requirements audit summary |
| `_docforge/requirements-audit.json` | Full normative requirements dossier with SHA-256 spec digests, `T0`–`T4` closure tiers, coverage %, code anchors, and orphan traces |
| `_docforge/api.json` | Structured Roslyn-extracted C# API signatures, XML docs, deprecation notices, and source locations |
| `_docforge/symbols.json` + `objects.inv` | Complete symbol index & Sphinx v2 Intersphinx inventory (`std:label:`, `dotnet:member:`, `cpp:func:`, `rust:fn:`, `req:item:`) |

```bash
# Instant offline token-budgeted context retrieval + knowledge-graph traversal (zero server, zero rebuild!)
docforge query --config docforge.json --req "SYS-001" --max-tokens 2000 --diagnostics json
docforge query --config docforge.json --symbol "crc8" --max-tokens 1500 --diagnostics json
docforge query --config docforge.json --term "closure attestation" --max-tokens 2000 --diagnostics json
```

### Step 3 — Combined ReqForge + DocForge Pipeline
```bash
# 1. Produce verified closure evidence with ReqForge
reqforge check --min-tier T3 --strict --format json
reqforge export --format bundle --output evidence/closure-bundle.json

# 2. Publish searchable 3-column HTML, Print HTML, EPUB, C#/C++/Rust APIs, Audit Register, llms.txt & Knowledge Graph
docforge audit --config docforge.json --strict --diagnostics json
```

---

## 3. Flagship `docforge.json` Configuration Reference

```json
{
  "schemaVersion": 1,
  "project": "MyProject",
  "version": "1.0.0",
  "source": "docs",
  "output": "_site",
  "strict": true,
  "requirements": {
    "sources": ["requirements/spec.md", "requirements/system.sdoc"],
    "reqForgeBundle": "evidence/closure-bundle.json",
    "output": "requirements/index.md",
    "minTier": "T3",
    "failOnStale": true,
    "failOnOrphanTraces": true
  },
  "api": {
    "projects": ["src/MyLib/MyLib.csproj"],
    "references": [],
    "output": "api/reference.md",
    "expandInheritdoc": true,
    "expandInheritdocPaths": true,
    "xmlIncludes": ["docs/shared-xdoc.xml"],
    "sourceBaseUrl": "https://github.com/org/repo/blob/main"
  },
  "doxygen": {
    "xmlDirectory": "build/doxygen/xml",
    "output": "api/native.md",
    "title": "C++ & SystemVerilog API Reference",
    "domain": "cpp"
  },
  "rustdoc": {
    "files": ["target/doc/my_crate.json"],
    "output": "api/rust.md",
    "title": "Rust API Reference",
    "domain": "rust",
    "sourceBaseUrl": "https://github.com/org/repo/blob/main"
  },
  "agentDocs": {
    "enabled": true,
    "rootLlmsTxt": true,
    "markdownMirrors": true,
    "summary": "Deterministic engineering docs, polyglot C#/C++/Rust API reference, and verified requirements."
  },
  "book": {
    "title": "The Engineering Manual",
    "chapters": ["index.md", "requirements/index.md", "api/reference.md", "api/native.md", "api/rust.md"],
    "printHtml": true,
    "epub": true
  }
}
```

---

## 4. Command Reference

| Command | Purpose |
| --- | --- |
| `docforge init` | Scaffold a minimal native `docforge.json` and starter pages |
| `docforge build [--config FILE] [--strict] [--diagnostics json]` | Deterministic transactional site + book + API + agent-corpus build |
| `docforge audit [--config FILE] [--strict] [--output FILE] [--diagnostics json]` | Full build + structured audit report (API coverage, requirements closure, chunks, graph, agent tokens) |
| `docforge query [--config FILE] [--term Q] [--req ID] [--symbol S] [--max-tokens N] [--diagnostics json]` | Instant zero-server token-budgeted context retrieval & cross-language knowledge-graph lookup |
| `docforge serve [--config FILE] [--host IP] [--port PORT]` | Local preview server with file-watching incremental rebuilds |
| `docforge verify-manual --manifest FILE [--corpus FILE]` | Assert exact semantic pages, targets, references, navigation, and diagnostics |
| `docforge assess --source DIR [--output FILE]` | Static Sphinx migration readiness assessment (zero Python execution) |
| `docforge capabilities [--output FILE]` | Emit versioned native and bridge feature matrix |
| `docforge clean-staging [--apply]` | Inspect or clean abandoned staging directories older than 24h |

---

## 5. Key Diagnostic Codes

- `DOC_REQ_DUPLICATE_ID`: Two normative requirements share the same UID across spec files.
- `DOC_REQ_UNRESOLVED_PARENT`: A requirement's `Parent` / `:links:` points to an unknown UID.
- `DOC_REQ_POLICY_TIER`: Requirement closure tier is below `requirements.minTier` (unless `WAIVED`).
- `DOC_REQ_STALE`: Requirement has staleness flags in the ReqForge bundle (`failOnStale: true`).
- `DOC_REQ_ORPHAN_TRACE`: A C#, C++, or Rust API `@satisfies`/`<satisfies>` tag references an unknown requirement UID.
- `DOC_API_COMMENT_MISSING`: Public C# API symbol lacks an XML doc comment.
- `DOC_REF_MISSING`: Unresolved `xref:` semantic reference (`std:label:`, `dotnet:member:`, `cpp:func:`, `rust:fn:`, `req:item:`).
