# Requirement closure: 100 iterations

Completed 100 sequential authored entries from `ba38d68`, with a build, independent peer review and local commit every ten. Full Windows coverage graphs ran at 50 and 100. Final clean code candidate `b09828abc881af662470d47bdd384ff8ccb5175b` received renewed full Windows and Ubuntu 24.04 WSL graphs. Controlled immutable package acceptance passed on both platforms at initial candidate `7d66745af462d87eb5744b942aa710c580aec34b`; production source and build helpers are unchanged through the later test-only repairs. Hosted acceptance remains manual-only; nothing was dispatched or pushed.

## Acceptance and status

The [bound ledger](../../../requirements/closure-evidence.json) selects DOC-031 through DOC-038, DOC-043 through DOC-046, DOC-048, DOC-054 through DOC-057, DOC-068, DOC-113 and DOC-116. Each has two dedicated `ClosureNNN_A/B` cases. All 40 passed exactly once on both platforms before the final canonical transitions reclosed those 20 clauses as Verified. Their exact normative statements and acceptance criteria are hashed and retained; 105 requirements remain Proposed. Broad parent capabilities do not inherit closure from their refinements.

| Clean candidate scope | Passed | Failed | Skipped | Native lines | Native branches |
|---|---:|---:|---:|---:|---:|
| Windows |695|0|7|91.8%|77.4%|
| Ubuntu WSL |698|0|4|91.8%|78.0%|

Both full graphs ran NUnit, Coverlet, ReportGenerator, requirements, documentation links, evidence indexing, frozen historical audit and final source comparison. Coverage covers Core/CLI, not the C# build helper. Different platform skip scopes and authored changes preclude claims of directly comparable coverage improvement. No new performance claim is made; earlier serial/bounded timing limits remain in the hardening/build-machine records.

Raw Windows capture digest: `3049cd8208e0ea4a9432a9689d3da9eb1cc0cf97e4f4dfe80f2233958a20222f`. Raw Linux capture digest: `7800ca628700f9b71024c6f99cbdf2cfd7088bbabbdb5157649f6001e98beddc`. These are distinct actual byte captures, not a claim of raw cross-platform equality. The ledger permits whole LF/CRLF variants for valid UTF-8 text in the code scope; binary inputs remain exact. Verification captures retain the complete broader run inputs while closure binds exact clauses plus the documented code/runtime-fixture scope.

The selected acceptance-portable/windows and acceptance-renewed/linux directories retain reports, captures, TRX and coverage summaries. TRX retains exact skips: two historical-only guards on each platform (CurrentRunHasContiguousRealArtifactRecords and CurrentSnapshotMatchesActualSources); two optional Python/Sphinx integrations on each (ProbeDetectsTamperedPayload and the pinned Sphinx acceptance case); three additional filesystem-link privilege skips on Windows. None of the selected 40 acceptance cases was skipped. The frozen 300-record historical iteration audit was checked without rerunning or rewriting those iterations.

## Review and corrections

Independent reviews are retained under reviews/. Repairs strengthened source-input validation, prohibited borrowing another requirement's case names, replaced an obsolete NUnit delegate, required actual CLI init failure outcomes, asserted sidebar entry presence, independently specified every diagnostic ordering key and checked all listed reading-chain endpoints. Failed compile attempts remain in local logs; passing pre-repair graphs remain distinctly saved. Intermediate journal hashes describe authored steps; final source captures include later repairs.

Earlier generic journal requirement associations are supporting context only. The explicit ledger and reviewed named tests establish these closures. The validator checks integrity and scoped source/test correspondence, not authenticity or independent proof that every graph job ran. Stable files are assumed during validation. Any change within the shared code scope requires reopening its Verified claims, a new committed candidate, new dual-platform evidence and re-review as described in the requirements workflow.

## Controlled packages and remaining work

Both saved packages/*/acceptance.json records passed the immutable `2c98fc8f7709c742e9401b557fc78af9687fad6a` -> `7d66745af462d87eb5744b942aa710c580aec34b` candidate pair (`0.1.0-dev` -> `0.1.0-dev.1` -> `0.1.0-dev`). They cover install, upgrade, rollback, payload integrity, authored-byte preservation, cold cross-version builds, warm reuse and preview. Package archives and binary logs remain under local build/ directories. This controlled native schema-1 gate was already established earlier and is repeated here; arbitrary released-version compatibility remains open.

Full upstream-manual migration (AutoAPI/runtime extensions/themes/substitutions), released-version compatibility, MSBuild/source-generator evaluation, inheritdoc XPath, diagram/math rendering and browser/EPUB reading-system validation remain priorities. No cosmetic or historical pass was generated to close them.
## Final repairs and renewed evidence

The first post-closure full graph failed one newline-portability fixture (694 passed, one failed, seven skipped): its temporary copy contained Verified clauses without their bound evidence. The repaired fixture creates its own Proposed catalogue/views before CRLF conversion; production verification enforcement is unchanged. All statuses were reopened while source evidence was renewed. Candidate `7cafcd2` then passed full graphs on both platforms, retained under renewal-1/.

Final review strengthened diagnostic-priority test data so lower-priority code values contradict path/line/column order. A sorter moving code before column would now fail. New source-bound full receipts were obtained after this test-only change before the 20 statuses were reclosed. Original acceptance/, initial-acceptance/, initial-closure-evidence.json and failed/ records remain unchanged. These repairs and renewals maintain the 100 authored iterations; they do not invent additional numbered passes. Final named-case, clause, metadata and documentation checks are recorded separately from historical intermediate hashes.

## Final post-closure verification

The full Windows graph after reclosure passed 695 tests, zero failures and seven explicitly recorded skips. NUnit, Coverlet, ReportGenerator, all five graph checks and final source comparison passed. Saved results are under checks/100/cf1b127817354baf898d37aa25560fb5/. Later edits correct documentation scope/coverage/skip descriptions and record evidence; they receive separate requirements, closure, link, index and artifact-integrity checks. Code inputs remain identical to the bound candidate.

## Receipt newline portability

A final actual Linux metadata check exposed mixed LF/CRLF bytes in the earlier Windows capture. A Git-clean worktree can still contain such bytes; the whole-file newline policy cannot derive that mixed hash from a Linux LF checkout. The failed check and prior ledger are retained under portability/, and the old acceptance-renewed/windows receipt is unchanged. All statuses were reopened while a fresh detached Windows checkout of the same b09828a code commit ran the complete graph (695 passed, zero failures, seven skips). Its consistently checked-out receipt is saved under acceptance-portable/windows and replaces only the Windows ledger pointer. No production code or validation policy changed.

Before final reclosure, requirements-closure and ordinary requirements validation passed on Windows and on a fresh native-LF Linux metadata checkout with the new receipt. The selected Linux full receipt remains at the same b09828a source. Use fresh whole-LF/CRLF checkouts for cross-platform binding and test the bound ledger on both runtimes before canonical closure. Raw captures remain distinct and unchanged. The earlier post-closure full Windows graph used the preceding receipt; the receipt-only correction received these separate cross-runtime guard and artifact checks.
