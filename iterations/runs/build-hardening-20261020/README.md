# Build hardening: 100 iterations

New run starting at ead3611 on 2026-10-20. Every ten authored iterations: compile, focused verification, independent peer review, repair findings and local commit. Full NUnit/Coverlet/ReportGenerator at 50 and 100. Package acceptance repeats if packaging behavior changes. No remote CI dispatch. Iterations count substantive code changes, meaningful regressions and review repairs, never bookkeeping or repeated builds. Historical runs and canonical requirement statuses remain unchanged.

Journal entries record actual changed-file byte hashes at each authored step. Requirement IDs are supporting associations, not acceptance claims. Check/review records live separately from historical checkpoint reports.

## Completed run

All 100 authored iterations are recorded in journal.jsonl. Build/check/review/commit cadence was every ten iterations; those operations were not counted as iterations. Journal hashes preserve the actual intermediate edits, including edits subsequently repaired. Final input captures and commits identify the verified revisions. No historical iteration was restarted or rewritten, no canonical requirement status changed, and no remote workflow was dispatched.

| Checkpoint | Local code commit | Final check result |
| --- | --- | --- |
| 10 | 4025573 | 43 passed, 0 failed, 0 skipped |
| 20 | 1045c7b | 50 passed, 0 failed, 0 skipped |
| 30 | f53dd51 | 68 passed, 0 failed, 0 skipped |
| 40 | fcc2f1e | 86 passed, 0 failed, 0 skipped |
| 50 | 7eb8c56 | Full: 558 passed, 0 failed, 6 skipped |
| 60 | b897540 | 99 passed, 0 failed, 0 skipped |
| 70 | d9fa931 | 106 passed, 0 failed, 0 skipped |
| 80 | 3419b1b | 115 passed, 0 failed, 1 skipped |
| 90 | bdb269a | 136 passed, 0 failed, 1 skipped |
| 100 | ed74d35 | Full Windows: 613 passed, 0 failed, 7 skipped |

Every checkpoint has an independent read-only review in reviews/. Findings were repaired and re-reviewed: source-capture omissions, malformed TRX counters, adapter skip-counter compatibility, lease acquisition races, subprocess deadlines, link confinement and portable device names. The final review found no blocking functional issue. Runtime execution was performed separately by the primary agent.

The changes validate helper arguments, publish JSON atomically, stream hashes, capture consumed verification inputs, fail closed on malformed test evidence, record five-job scheduling intervals, reserve artifact directories before compilation, bound subprocess receipts and deadlines, parse Markdown references/images, constrain archives and verify declared artifact bytes. Manual acceptance now invokes PackagePair rather than an obsolete shared-helper path. Native product source is unchanged in this 100-iteration run.

## Full graphs and skip scope

The pinned SDK was 10.0.402. Windows checkpoint 100 used build/verification/hardening-100-f5cb0fc685eb4c68b29f553369944ac1. It captured the authored worktree with Git parent bdb269a, then that code was committed as ed74d35ab4b15776debe0dc7f22a5dbcf7f73c93. The input file hashes describe the actual tested bytes; sourceParent alone is not a clean-tree claim.

Ubuntu 24.04.5 under WSL2 fast-forwarded a clean checkout to ed74d35 and passed **616 tests, 0 failed, 4 skipped**. Its raw directory is /home/jeffd/docforge-build-20261020/repo/build/verification/hardening-100-linux-20261021T024736Z; retained input/report/TRX/coverage/scheduling records are in validation/linux-full/. This establishes the current C# graph on local Linux WSL, not a new hosted Ubuntu run.

Both full graphs completed NUnit, Coverlet, ReportGenerator, the five independent checks, final source comparison and reporting. The new verify-artifacts command passed against both complete raw evidence directories after reporting. Saved checks/ and validation/ contain selected records; their manifests also reference raw artifacts retained in the original directories, so copying only the selected records does not recreate the complete manifest tree.

| Full graph | Core/CLI lines | Core/CLI branches |
| --- | --- | --- |
| Windows 50 | 91.8% (1721/1873) | 77.3% (2322/3001) |
| Windows 100 | 91.8% (1721/1873) | 77.3% (2322/3001) |
| Linux WSL 100 | 91.8% (1721/1873) | 77.8% (2335/3001) |

Coverage remains the native Core/CLI collector scope; it is not build-helper coverage. Focused checks do not enable coverage and their percentages are not compared with full runs. Platform percentages are not a quality ranking: Linux executed three link cases skipped on Windows.

Windows skips are two historical evolution-run guards, two explicitly disabled Python/Sphinx integrations and three link-creation privilege cases. Linux executed all three link cases, including the new documentation-link guard; its four skips are the same historical guards and optional integrations. The reports retain exact names and reasons.

## Immutable package acceptance

The maintained PackagePair target passed on Windows and Linux from clean ed74d35. packages/windows/acceptance.json and packages/linux/acceptance.json retain package identities/hashes and actual step receipts. Baseline source remains 2c98fc8f7709c742e9401b557fc78af9687fad6a. Both exercised 0.1.0-dev -> 0.1.0-dev.1 -> 0.1.0-dev using immutable Git archives, installed payload comparisons, strict cold builds, complete warm reuse, HTTP preview probes and preserved authored bytes at each transition. Package compilation used a four-worker budget. Installed Linux apphosts used DOTNET_ROOT=/usr/local/share/dotnet.

Raw acceptance roots are Windows build/release-pair/d9d94d473b984661a66f8be54b0f5b6b and Linux /home/jeffd/docforge-build-20261020/repo/build/release-pair/3df3fb0fb26946b8b235577f05c9f378. Platform package hashes differ and are preserved separately. This is controlled native schema-1 development-pair compatibility, not arbitrary released-version compatibility or graceful preview shutdown. Earlier controlled Windows/Linux package evidence remains valid for its own source.

## Comparable measurements and binary logs

Two sequential Windows wrapper invocations used -Iteration 100, matching Jobs/-m budgets, separate cold compiler directories, warm SDK/NuGet caches, no coverage and the identical filter `FullyQualifiedName~ParallelBuildCases|FullyQualifiedName~HardeningReportCases|FullyQualifiedName~HardeningArtifactCases`. No other DocForge validation was intentionally overlapped with this pair. Both passed 36 tests without skips, and sourceDigest and testIdentityDigest matched exactly. Native parallel tests independently compare cold/warm output bytes and diagnostics.

| Workers | Wrapper wall seconds | Compile target | Checks target | Peak observed checks |
| --- | --- | --- | --- | --- |
| 1 | 70.92 | 40.40 | 23.26 | 1 |
| 4 | 31.17 | 18.28 | 10.27 | 4 |

This single ordered pair is an observation, not a general speedup guarantee. Cache order, machine load and scheduling can affect it; the earlier build-machine run had mixed timing results. No full-suite throughput claim follows from this focused comparison. analysis/timing-hardening.json records exact scope, digests and raw paths; retained per-run records and decoded binary logs are under analysis/. The graph binary logs show Compile before Capture, the five checks, then Verify. Compilation occurs in a subprocess: each nested compile.binlog contains five Csc tasks; the outer graph log alone cannot establish compiler task counts.

A persistent hardening-dev compiler directory first refreshed to the new Git revision in 16.57 seconds (five Csc tasks and 31 changed output copies). Generated informational versions include the commit ID, so this was not an unchanged-revision incremental sample. The subsequent identical build took 3.01 seconds, ran zero Csc tasks and preserved all 297 output file hashes, with no additions/removals. Both measurements and before/after hashes are retained. Full verification still defaults to isolated compiler directories; sequential focused checkpoints explicitly reused hardening-dev and do not establish concurrent safety for a caller-shared CompileRoot.

The existing archived BinaryLogReplayEventSource reader was used without source edits. When built inside repository policy it needed Nullable=disable to retain its original analysis context; the initial nullable-warning-as-error attempt is retained in failures/. This override was only for the analysis reader, never the product/full verification graph.

## Failures, integrity and remaining limits

The first checkpoint-50 report failed despite successful tests because the actual adapter emitted notExecuted=0 alongside skipped result records. checks/050-failed-adapter-counters/ preserves that attempt. Reporting now accepts zero or the exact observed skip count, retains the raw counter and derives skips from result records; contradictory nonzero and other abnormal counters still fail. A fresh full graph passed after the repair.

Other retained driver records include compiler-caught API/character-literal errors, initial test expectation failures and subsequent retries. The first final Linux launcher stopped before graph execution because its inherited Windows PATH contained spaces; a script with an explicit Linux PATH proceeded. None of these attempts is counted as a successful gate. A generated Roslyn inline-task CS0162 warning remains visible in graph logs; it does not indicate a failed build. Archived evidence was not edited to hide these results.

Artifact integrity checks verify declared bytes, not provenance/authenticity, and assume stable filesystem components rather than hostile concurrent replacement. Cancellation deadlines cover direct-process exit and pipe draining. Descendants of an already-exited parent can survive; the inherited-pipe regression explicitly cleans its child. Build-lifetime lease release and contention were exercised on both systems, but forced-termination cleanup was not separately stress-tested. Failure markers do not promise cancellation receipts. Git archive capture still uses the existing in-memory GitBytes path.

DOC-010 and DOC-029 journal associations support build determinism and isolation review; package reports additionally support the existing controlled DOC-026/DOC-107/DOC-108/DOC-109 gate. They do not supersede each requirement's acceptance clauses. Full upstream-manual Sphinx migration, arbitrary released-version compatibility, MSBuild/source-generator API evaluation, inheritdoc XPath, diagram/math rendering and browser/EPUB reading-system validation remain open. Canonical statuses remain unchanged.
