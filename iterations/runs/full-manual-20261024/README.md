# Full upstream-manual migration, 2026-10-24

Completed for the pinned MIT-licensed sphinx-notfound-page 1.1.0 manual: all eight authored pages and three generated API pages. Native adaptation and actual Sphinx execution have separate acceptance gates. [Migration commands and scope](../../../docs/real-manual-migration.md) describe the frozen API snapshot, native theme controls and explicit runtime adaptations.

## Final evidence

Clean code candidate: `82dd61626d6aea4009dbbdec557e234f7dca5221`.

| Full graph | Passed | Failed | Skipped | Core/CLI lines | Core/CLI branches |
| --- | ---: | ---: | ---: | ---: | ---: |
| Windows | 759 | 0 | 5 | 97.0% (1823/1879) | 81.5% (2454/3011) |
| Ubuntu 24.04 WSL | 762 | 0 | 2 | 97.0% (1823/1879) | 82.0% (2472/3011) |

Both ran the full-manual reference and existing optional Sphinx integrations. Both completed all five graph jobs, NUnit, Coverlet, ReportGenerator, final source comparison and reporting. The original complete artifact directories passed `verify-artifacts`.

Windows skipped the two historical-run guards and three filesystem-link cases because link privileges were unavailable. Linux skipped only the historical-run guards. Neither platform skipped Sphinx integration. These executions include more integrations than earlier runs with bridge skips, so percentages must not be compared as if execution scopes were identical.

Raw selected reports, captures, TRX, coverage summaries and successful native/Sphinx receipts are in `full-windows` and `full-linux`. [manual-evidence.json](manual-evidence.json) records their exact hashes. These selected copies are not complete artifact directories. Original full artifacts remain locally at:

- Windows: `C:/Users/jeffd/Documents/Codex/df-manual-final-82dd616/build/verification/full-windows-82dd616`
- Linux: `/home/jeffd/docforge-manual-20261024/repo/build/verification/full-linux-82dd616`

The closure ledger binds these reports, actual source captures and both named closure cases. Final independent clause review found no blocker. **Only DOC-018 transitions to Verified**; the other 124 requirements remain Proposed. The ledger's earlier twenty claims pass automated eligibility with the fresh receipts, but this task did not re-review their complete clauses.

## Independent scopes

Native contains eleven content pages; Sphinx contains fourteen including its indexes/search. Neither expected manifest uses omission allowances. Checks cover prose, code whitespace, API signatures/parameters/types/values, exact original asset bytes, rendered references/targets, sidebar/API navigation, native search exclusion and resource resolution from a nested 404 URL. Warm native publication is byte-identical within each platform. Missing/corrupted content and failed builds are tested explicitly, including preservation of the previous publication.

The original standard Sphinx build passed with warnings treated as errors. The separate nitpicky baseline produced ten unresolved external-type warnings; its unsuccessful log remains in `reference/nitpicky-failure.log`. Final bridge logs have no warnings under standard policy. Each platform's actual interpreter/package fingerprints and wheel hashes are retained separately. Installed extension bytes match the pinned originals.

Separate migration-tool-only coverage passed 22 tests: **160/160 measured lines (100%) and 175/210 branches (83.3%)**. The CLI entry point and compiler-generated code are excluded by that collector. This is separate from the Core/CLI full-suite scope. Its first attempt hit Windows process working-directory length; the successful run used a shorter unique artifact directory.

Two deliberate Core mutations at `da30bba` were detected: including nosearch pages fails the search metadata test; dropping image targets fails the seeded local-link test. The exact replacements and failed-mutant TRX are in `mutations`. Those two Core files are unchanged at the final candidate. This is two targeted experiments, not a broad mutation score. Randomized local-link testing uses seed **18024**. Optional fuzz tooling remains removed at the user's request; no new fuzz campaign is claimed.

## Reviews and repairs

Independent agent reviews found missing code/API checks, asset byte integrity, stale API source binding, significant whitespace loss in comparisons, missing live bridge link/target checks and insufficient injected-error identification. Those findings were fixed and re-reviewed. A full Linux attempt then exposed standard `lib`/`lib64` environment aliases; matching aliases are now accepted and differing payloads rejected, with a regression test. Ubuntu's patched pip payload was replaced with the official pinned 26.2.1 wheel to satisfy artifact provenance.

Initial focused attempts passed 22/failed 1 (DOM assertion) and passed 27/failed 1 (Windows separator assertion). The repaired focused graph passed 30/30; Windows alias verification passed 2/2 and Linux full-manual focused verification passed 22/22. Their scopes and raw digests remain distinct. Initial `da30bba` full attempts were cancelled after the observed portability failure; they are not acceptance receipts. Launch quoting failures and the patched-pip mismatch remain in local logs under `build/manual-migration-20261024`.

No remote workflow was dispatched. Packaging/installation behavior did not change; no new package acceptance is claimed. Earlier controlled Windows/Linux package evidence remains valid for its recorded candidate pair. Arbitrary versions/extensions, RTD visual identity, automatic fallback generation without authored 404 content, browser validation and EPUB reading-system acceptance remain outside this pinned-manual gate.