# DocForge Engineering Manual {#home}

**DocForge** is a deterministic, polyglot documentation, API reference, requirements audit, and AI-agent corpus publishing engine — built to replace **DocFX/XDoc**, **Sphinx (+ MyST + Breathe + Sphinx-Needs)**, and **Doxygen HTML** in the agentic and human era.

## Self-Dogfooding Closed Loop {#self-dogfooding}

This manual is built by **DocForge** itself and audited live against **ReqForge** closure evidence:

- Every flagship requirement ([DF-REQ-001](xref:req:item:DF-REQ-001), [DF-REQ-002](xref:req:item:DF-REQ-002), [DF-API-001](xref:req:item:DF-API-001), [DF-API-002](xref:req:item:DF-API-002), [DF-API-003](xref:req:item:DF-API-003), [DF-AGT-001](xref:req:item:DF-AGT-001), [DF-AGT-002](xref:req:item:DF-AGT-002), [DF-AGT-003](xref:req:item:DF-AGT-003), [DF-UI-001](xref:req:item:DF-UI-001)) is authored in aviation-grade **EARS + ISO/IEC/IEEE 29148** syntax.
- **ReqForge** parses DocForge's C# source & NUnit test ASTs, ingests live `.NET TRX` test results and Coverlet Cobertura coverage, and enforces `T3_WITNESSED` closure for every `flagship`-tagged requirement.
- **DocForge** ingests ReqForge's `closure-bundle.json`, generates the [Live Requirements Audit Register](requirements/index.md), and emits `_docforge/llms.txt`, per-page Markdown mirrors (`_docforge/md/*.md`), heading-aware RAG shards (`_docforge/agent-chunks.jsonl`), and the cross-language traceability graph (`_docforge/knowledge-graph.json`).

```mermaid
flowchart LR
  Specs["EARS Specs (.md / .sdoc)"] --> ReqForge["ReqForge (AST + TRX + Cobertura -> T3_WITNESSED)"]
  ReqForge --> Bundle["closure-bundle.json / DSSE"]
  Specs --> DocForge["DocForge (audit --strict)"]
  Bundle --> DocForge
  DocForge --> Human["3-Column HTML + Print + EPUB"]
  DocForge --> Agent["llms.txt + md/ + chunks.jsonl + knowledge-graph.json + query"]
```

## Quick Links {#quick-links}

- [Writing Software Requirements: EARS + ISO/IEC/IEEE 29148](requirements-standard.md)
- [Live Requirements Audit Register](requirements/index.md)
