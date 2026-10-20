# Twenty-iteration product improvement scorecard

All 20 iterations are complete and accepted by the AI-assisted product/code reviewer. No Git commits were made during the iterations; one local commit follows completion. Baseline source parent: `c69ad6d532defccb58d4486ceb955e002897a57d`.

Scores are reviewer judgments, not measured reliability, independent human endorsements or competitor parity. Each score is the arithmetic mean of five equally weighted dimensions: authoring/API correctness, runtime reliability, publishing/accessibility, onboarding/docs, release/evidence.

| Dimension | Baseline | Final |
|---|---:|---:|
| Authoring/API correctness | 7.5 | 8.4 |
| Runtime reliability | 6.5 | 7.2 |
| Publishing/accessibility | 5.5 | 6.8 |
| Onboarding/docs | 6.5 | 7.2 |
| Release/evidence | 6.5 | 7.1 |
| **Overall /10** | **6.50** | **7.34** |

| Iteration | Improvement | Reviewer score /10 |
|---|---|---:|
| 1 | Independent verification and CI evidence | 6.54 |
| 2 | Preview watcher recovery | 6.60 |
| 3 | Interrupted publication recovery | 6.66 |
| 4 | Canonical API overload identities | 6.70 |
| 5 | Relative reST document roles | 6.74 |
| 6 | Implicit reST reference captions | 6.76 |
| 7 | Glossary alias groups | 6.78 |
| 8 | Shared reST heading hierarchy | 6.80 |
| 9 | Constructed generic inheritance | 6.82 |
| 10 | Exception inheritance section identity | 6.84 |
| 11 | Collision-safe page controls | 6.90 |
| 12 | Print chapter HTML reference preservation | 6.96 |
| 13 | EPUB resource closure preflight | 7.02 |
| 14 | Readable native reST EPUB semantics | 7.08 |
| 15 | Structured duplicate content ID diagnostics | 7.10 |
| 16 | Current bridge and theme documentation | 7.14 |
| 17 | Verified first-manual onboarding | 7.24 |
| 18 | Additive multi-run evidence index | 7.28 |
| 19 | Declared plugin-private managed dependencies | 7.30 |
| 20 | Integrated verification and acceptance evidence | 7.34 |

Each numbered JSON preserves the reviewer decision, feedback, score vector and actual verification. Scores increased only after the scoped change was accepted; failed attempts were corrected before acceptance. Iterations 16 and 17 used documentation crosschecks and a fresh-directory CLI smoke build respectively, rather than claiming NUnit results.

## Final verification

Clean Release build with zero warnings/errors. NUnit: **444 passed, 0 failed, 4 skipped (448 total)**. Coverlet and ReportGenerator: **96.6% line coverage (1767/1828)** and **79.8% branch coverage (2386/2989)**. Python evidence-index unit tests: **2 passed**. Source capture remained unchanged during final verification.

The first full attempt found an older title-identity fixture inconsistent with the new EPUB closure policy and a PowerShell coverage variable collision; both were corrected and the entire suite reran. Final source digest: `0146a3d8d97303214c1ce0f8b9b70cf880648e30066db03ad3a07e5bab1f3286`.

[Saved verification report](final/verification.json), [input hashes](final/inputs.json), [TRX results](final/results.trx), and [coverage summary](final/Summary.json) retain exact final artifacts. The complete local HTML coverage report is under `build/verification/020/e82d0d4df7604c43ad9f7f3187e07547/html/index.html`. Earlier failed attempts remain in local ignored build/verification directories. Historical run journals/checkpoints were not rewritten.

Skipped cases:

- `CurrentRunHasContiguousRealArtifactRecords`: evolution-run-only historical schedule guard.
- `CurrentSnapshotMatchesActualSources`: historical evolution capture applies only to its own scheduled run.
- `Acceptance: filesystem links cannot escape source roots`: Windows filesystem-link privilege unavailable.
- `ReplacedOutputLinkCannotDiscardBackup`: Windows filesystem-link privilege unavailable.

## Product assessment and remaining work

Strengths now include native manual/API authoring, explicit references, recovery of interrupted publication, recoverable preview roots, accessible ID associations, safer book output, declared managed plugin helpers, and a verified first-build path.

Remaining acceptance gates include remote Windows/Linux CI, real two-version package upgrade/rollback (#17), browser accessibility interaction, external EPUB conformance, full-manual compatibility and the skipped filesystem-link behaviors. Native reST remains a subset; arbitrary Python/Sphinx extensions use the explicit bridge. Custom-theme CSS/JavaScript references are not automatically rewritten. Some content diagnostics identify the page rather than exact conflicting source lines.

One consolidated competitor-capability task was created at the end: [GitHub #20 — Product roadmap](https://github.com/jeffadickson/DocForge/issues/20). It prioritizes ten absent/partial capabilities with official references and acceptance targets. [Local task text](FEATURE-GAPS.md) preserves the same scope; correctness/release gates remain separate.

