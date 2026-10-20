# DocForge peer review — 2026-10-20

Reviewed baseline: `95ba4b34fba7d3cd273263891523688cf36e26e3`. Three AI-assisted peer reviewers independently inspected authoring/API, runtime operations and publishing. These are AI judgments, not human expert endorsements. Reviewers inspected code/tests; the coordinating agent implemented changes and ran verification.

## Overall product assessment

**7.56/10 (about 7.6/10): a credible focused beta for .NET manuals and C# API references, suitable for controlled pilots.** Its strongest characteristics are explicit input boundaries, native authoring and API extraction, offline site assets, preservation of published output, and unusually clear evidence/compatibility limits. The first-build documentation now gives a practical entry point.

The principal weakness is semantic completeness where features meet. This review found failures in generic inheritance plus method-parameter renaming, component composition plus root-relative navigation, print combination plus URL queries, and plugin metadata plus failure recovery. The resulting regressions exercise these interactions rather than only checking that output files exist.

Reader polish and broader workflows remain opportunities: project-aware extraction, code reading tools, heading-level search, redirects and first-class appearance controls. Release confidence still needs actual cross-platform operational, browser, reading-system and two-version package acceptance. These gates and the existing capability roadmap remain visible in [issue #20](https://github.com/jeffadickson/DocForge/issues/20).

| Dimension | Peer assessment /10 | Basis |
|---|---:|---|
| Authoring/API | 8.4 | Revised generic inheritance, visible exception contracts, composed reST navigation |
| Runtime | 7.6 | Published-site preservation and input snapshots; corrected metadata and listener failure boundaries |
| Publishing/accessibility | 7.5 | Corrected print URL transformations and useful EPUB structure; browser/reader acceptance remains |
| Onboarding/docs | 7.2 | Working first-manual path; installed/release workflows still need acceptance |
| Release/evidence | 7.1 | Actual local integration evidence; remote/platform and release gates remain separate |
| **Equal-weight overall** | **7.56** | Fresh subjective snapshot; not a reliability probability or an automatic continuation of the earlier score series |

## Findings and completed revisions

All seven findings were medium priority (P2). No unresolved blocker remains in the revised code within the reviewers' scope.

| ID | Finding | Revision and evidence |
|---|---|---|
| PR-01 | Inherited generic member docs retained unavailable containing-type names | Substitute constructed containing-type arguments; preserve lexical ownership of original method-parameter attributes. Tests cover method/property/interface, closed/renamed/shadowed parameters, introduced-name capture and multilevel inheritance. |
| PR-02 | Rendered exception contracts hid their exception type | Display each canonical exception identity with its description and link local/configured related symbols; preserve readable external identities without inventing unresolved strict links. Output-level regression. |
| PR-03 | Imported reST toctrees could leave their component root | Reuse bounded docset normalization for root-relative and sibling targets; reject escaping parent paths with source diagnostics. Actual composed-build and prior-output-preservation regressions. |
| PR-04 | Ordinary plugin metadata getter failures escaped diagnostics | Capture all metadata once during guarded loading; normalize errors and dispose failed contexts. Four throwing-getter cases and a once-per-load case. |
| PR-05 | Watcher initialization failure could leave preview port bound | Move watch construction inside listener cleanup; an injected initialization failure verifies immediate port rebinding. |
| PR-06 | Query-bearing selected-chapter print links left the book | Strip query for selected-chapter lookup and deliberately drop it when producing in-book fragments; documented policy and actual two-chapter regression. |
| PR-07 | Print treated protocol-relative external links/images as local | Preserve network-path URLs before site-path rewriting; exact href/src regressions. |

## Review iterations

The initial review identified the seven defects and the orphan-stage follow-up. The first implementation received re-review; authoring review found a generic-parameter name collision. The revised implementation passed 17 focused regressions, then review identified a further introduced-name capture case. Original method-owned XML attributes are now captured before substitution; two additional direct/multilevel tests cover that case. All three reviewers approved the final code subject to verification, which subsequently passed.

The first focused attempt had two test-fixture assertion failures: an escaping toctree correctly throws a content exception rather than returning a failed result, and a typeparamref's name is an XML attribute rather than text content. The assertions were corrected without weakening the behavior checks. Earlier attempts remain in ignored build/verification directories.

## Verification

- Clean Release build: zero warnings/errors.
- NUnit: **463 passed, 0 failed, 4 skipped; 467 total**, including **19 new peer regressions**.
- Python evidence-index tests: **2 passed**.
- Coverlet/ReportGenerator: **96.6% lines (1771/1833)** and **80.2% branches (2388/2977)**.
- Captured sources unchanged during final verification.
- Source digest: `666d01cc2db783f85fb6da0a136a3730de2e5aeaaf6a6cb014ac4b9e6f72a1c6`.

[Verification](final/verification.json), [source hashes](final/inputs.json), [TRX results](final/results.trx), and [coverage summary](final/Summary.json) preserve final evidence. Full local coverage HTML: `build/verification/000/394b454d41184ae694aad7c7ba954869/html/index.html`. Earlier product-run evidence was not rewritten.

The four skips are the two evolution-only historical guards, the source-root link escape case and the replaced-output-link recovery case. Both link tests require unavailable Windows filesystem-link privileges. This review does not claim remote CI/Linux acceptance, browser interaction, power-loss endurance or EPUB conformance.

## Work added to #20

[Issue #20](https://github.com/jeffadickson/DocForge/issues/20) now includes all seven completed fixes and these remaining items:

- Conservative cleanup/reporting of staging directories abandoned before publication intent exists, with ownership checks, lease protection and safe age/identity rules.
- A contract decision on reflection-wrapped plugin-constructor cancellation; test propagation if supported.
- Browser accessibility/print and EPUBCheck plus representative reading-system acceptance.
- A composed acceptance journey across components, API, custom theme, incremental rebuilding and both book outputs on Windows/Linux.
- The existing real two-version package upgrade/rollback gate (#17).

The practical priority is stronger end-to-end acceptance and the P1 capability decisions already in #20, followed by reader polish. Current Markdown raw-HTML fallback and trusted/default-context plugin boundaries remain explicit.
