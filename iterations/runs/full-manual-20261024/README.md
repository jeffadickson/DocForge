# Full upstream-manual migration, 2026-10-24

This run migrates all eight authored sphinx-notfound-page 1.1.0 pages and three generated API pages. It preserves the pinned original corpus and separates native adaptation from Sphinx execution. See ../../../docs/real-manual-migration.md for the contract and commands.

The reviewed candidate's focused graph passed 30 tests, zero failures and zero skips. All five graph jobs and final source/report checks passed. Core/CLI-only coverage was 56.3% lines (1059/1879) and 38.1% branches (1150/3011); this focused scope is not comparable with full-suite percentages. The raw focused receipts preserve their actual edited-worktree source hashes and parent commit; they are not clean-candidate closure evidence.

Separate reference logs retain standard Sphinx success, the ten nitpicky unresolved external-type warnings, and the actual DocForge bridge result and wheel-backed Python lock. Native has eleven content pages. Sphinx has fourteen pages including indexes/search. Installed notfound module bytes matched the pinned originals. Native expected manifests have no omission allowances.

Reviews found and prompted fixes for: missing code/API checks, asset byte integrity, stale generated API source binding, significant code whitespace, live bridge links/targets, and confirming the specifically injected reference error. Final review found no remaining blocker. Failed focused attempts remain locally under build/manual-migration-20261024: first 22 passed/1 failed (DOM test assertion); second 27 passed/1 failed (Windows separator assertion). Both were repaired before the saved successful run.

Full Windows/Linux graphs, separate migration-tool coverage, deliberate code mutation checks and final DOC-018 evidence binding are pending. Canonical statuses remain Proposed. No remote CI has been dispatched, no packaging behavior changed, and no new package acceptance is claimed. Optional fuzz tooling remains removed at the user's request; this run uses deterministic negative/corruption tests and a randomized local-link test with seed 18024.
## Linux portability repair

The first full candidate was cancelled after Ubuntu exposed standard lib/lib64 virtual-environment aliases. The runtime provenance check now accepts matching aliases and rejects any differing payload. A dedicated test covers both decisions. Windows repair verification passed 2/2; Ubuntu full-manual focused verification passed 22/22, with no skips. Ubuntu's distro-patched pip payload was replaced with the official pinned 26.2.1 wheel so the environment lock could verify exact wheel provenance.

Separate migration-tool-only coverage passed 22 tests: 160/160 measured lines (100%) and 175/210 branches (83.3%). Program.cs and compiler-generated code are excluded by that collector; these figures are separate from Core/CLI coverage. Its first attempt failed due to Windows process working-directory length and was repeated under a shorter unique artifact root.

Both deliberate code mutations at da30bba were detected: including nosearch pages fails the search metadata test; dropping image targets fails the seeded link test. These two Core files are unchanged by the portability repair. This is two targeted mutation experiments, not a broad mutation score. The raw TRX and exact replacements are retained. Full clean-candidate Windows/Linux graphs and final closure binding remain pending.
