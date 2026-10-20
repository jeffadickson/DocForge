# Build-machine validation, 2026-10-20

Implementation: `4827d8e72b2fc5ce19c4dffa1efc81237351a141`. SDK: **10.0.402**. Platforms: Windows 10.0.26200 x64 and Ubuntu 24.04 x64 under WSL2. No GitHub workflow was dispatched. This is a new validation record, not a restart of a historical iteration run.

## Changes and baseline failures

The clean clone started at handoff `7fa36666d092592b9483a0b0a1a1773e7f6c9e05`. Windows initially had only SDK 8; SDK 10.0.402 was installed in the surrounding workspace. WSL already had the pinned SDK.

Original Windows verification failed requirements validation after CRLF conversion and the evidence-index golden test (490 passed, one failed, six skipped). Original Linux verification failed the index test (492 passed, one failed, four skipped); a relative ArtifactDir also split outputs under tools/. The saved index includes earlier capture hashes that do not all equal either current LF or CRLF bytes. Saved records and archived evidence were preserved. The test now compares semantic index records and independently checks freshly generated actual-byte digests; the pinned historical audit still guards frozen evidence.

Overlapping original Windows runs reproduced compiler copies blocked by testhost. The graph now uses per-run compiler intermediates/binaries and test fixtures, normalizes evidence paths, and propagates compiler paths to test package probes. Jobs are validated before compilation. Non-coverage runs no longer enable Coverlet through their settings file. Pre-cancelled helper commands fail before launching a process.

An initial changed Windows run exposed mixed separators in the new test override; normalizing Suite.Artifacts fixed those assertions. An initial changed Linux run lost worker 4 (MSB4166), without a diagnostic file. Its cause remains unproven. Nested build servers/node reuse and wrapper node reuse are now disabled; the final run passed. See failed-attempts.json and the original local logs for these attempts.

## Full verification

| Platform | Run directory under build/verification | Passed | Failed | Skipped | Line / branch coverage |
| --- | --- | ---: | ---: | ---: | --- |
| Windows | 000/7ae26f517f7c49cf9229500d12cc693c | 493 | 0 | 6 | 91.8% / 77.3% |
| Ubuntu WSL | linux-full-final | 495 | 0 | 4 | 91.8% / 77.8% |

Both compiled without warnings/errors and passed requirements, local documentation links, evidence indexing, the frozen audit and serialized NUnit/Coverlet/ReportGenerator. Final source comparisons passed. Capture parents identify the pre-change handoff, while inputs.json records the actual changed files tested. Windows capture hashes matched the implementation checkout exactly before the later documentation-only evidence edits. The WSL pre-commit snapshot is preserved in its named local Git stash; its tracked content matches the implementation commit after checkout newline conversion, with the new tests.runsettings retained in the stash's untracked tree.

Each platform directory retains the original verification.json, inputs.json, TRX, coverage summary, extracted skips, binlog target events and a retained-file hash manifest. These are selected artifacts; the verification report's larger artifact map refers to its original local run directory. Full coverage XML, HTML, binary logs, compiled outputs and fixtures remain in those ignored run directories. Coverage covers Core/CLI, including unexecuted optional bridge code; the skip/branch differences prevent treating these figures as interchangeable with other scopes or platforms.

Windows skips: two historical-only guards, two optional Python/Sphinx integrations and two filesystem-link privilege cases. WSL skips only the historical guards and optional integrations. Exact names/reasons are in skips.json. Historical runs were not restarted.

## Concurrency, failures and worker budgets

Windows concurrent-stable used two workers while the final four-worker coverage graph was active: all five jobs, 32 focused tests and source comparison passed, with separate outputs and no compiler-copy contention. concurrency/ retains its capture/report/TRX. Another overlapping development attempt passed its tests but rejected subsequent source edits; it did not produce a success report. Invalid budgets 0, -1, abc and 1025 failed before compilation (budget-validation.json). Existing abnormal-result, source-change, native cancellation and transactional-publication tests remain in the full suite.

Jobs controls nested compilation/package budgets; the outer -m budget must match explicitly. Native document workers are a separate API setting, and NUnit remains serialized. Native serial/parallel tests compare cold/warm output bytes, deterministic diagnostics and preservation of prior publication on failure. Ordinary direct solution builds still share their default compiler workspace and must not overlap without separate absolute BuildRoot values.

## Timings and incremental compilation

All measured graphs used identical committed source captures, evidence-index bytes and sorted test-name/outcome sets (32 passed, zero skipped), with coverage disabled, warmed NuGet caches and fresh compiler workspaces. Source and output-equivalence digests are in timing/measurements.json. Measurements ran sequentially on a shared host; other host activity was not controlled.

| Run | Workers | Wall seconds | Compile target seconds | Checks target seconds | Peak overlapping checks |
| --- | ---: | ---: | ---: | ---: | ---: |
| 4-a | 4 | 55.42 | 38.56 | 14.67 | 3 |
| 4-b | 4 | 60.52 | 48.02 | 9.86 | 4 |
| 1-b | 1 | 59.62 | 47.48 | 9.80 | 1 |

There is **no consistent demonstrated parallel speedup** in this small focused sample. These are not full-suite throughput or native-parser benchmarks. The earlier 1-a run (42.53 seconds) overlapped the end of Windows full validation and is retained but excluded from the comparison. The SDK BinaryLogReplayEventSource reader and measurement script are retained in analysis/. Per-run reports were finalized after closing redirected console logs, so their artifact maps hash complete files rather than live log prefixes; the measured wall interval excludes this report finalization.

A separate unchanged-source solution build reused one persistent BuildRoot: 32.72 seconds cold compiler workspace, 4.21 seconds warm. Binary logs show five Csc tasks cold and zero warm. A further warm build preserved all compiled-output file hashes (incremental-before.sha256 equals incremental-after.sha256). This establishes incremental reuse on this machine, not a general speedup guarantee. Unique verification workspaces deliberately do not reuse intermediates across runs.

## Immutable installed-package acceptance

Both windows-package/acceptance.json and linux-package/acceptance.json passed from clean commit 4827d8e, with baseline `2c98fc8f7709c742e9401b557fc78af9687fad6a`: 0.1.0-dev -> 0.1.0-dev.1 -> 0.1.0-dev. Source archives compiled within a four-worker budget; package hashes/source identities, installed payload bytes, strict cold builds, complete warm cache reuse, preview HTTP probes and preserved authored bytes passed at each ordered transition. Raw packages/logs remain under Windows build/release-pair/db286a9e10a44733b8252bf0b9bab354 and WSL build/release-pair/22d26780cda74c0a9b5483452fb5a68b.

The first WSL package attempt failed because installed apphosts could not discover the nonstandard /usr/local/share/dotnet runtime. linux-package/missing-runtime-attempt.json preserves that failure. Retrying in a fresh acceptance directory with DOTNET_ROOT=/usr/local/share/dotnet passed. This is the controlled native schema-1 development pair, not arbitrary released-version compatibility or graceful preview-shutdown evidence. Earlier Windows/Ubuntu GitHub package evidence remains valid for its earlier source and scope.

## Scoped requirement associations and remaining gates

- DOC-010: native serial/parallel cold/warm hash and diagnostic comparisons; broader external-input acceptance remains separate.
- DOC-026, DOC-107, DOC-108, DOC-109: retained controlled package reports, source/package hashes and ordered installed transitions; this is not a released-platform declaration or arbitrary-version gate.
- DOC-027, DOC-111, DOC-112: existing failure-preservation/recovery cases executed in the full suites; optional real bridge-runtime acceptance remains skipped.
- DOC-029, DOC-118, DOC-119, DOC-120: existing writer/input-generation cases ran, subject to the explicit Windows link-privilege skips. Graph compiler isolation is supporting build-tool evidence, not a substitute for product writer-lock acceptance.

Canonical requirement statuses remain unchanged. Full upstream-manual Sphinx migration, arbitrary release compatibility, MSBuild/source-generator API evaluation, inheritdoc XPath, diagram/math rendering and browser/EPUB reading-system validation remain open. Linux validation here is WSL2, not a new hosted Ubuntu run. The unexplained earlier worker loss remains a recorded risk despite the successful retry. Later changes after the implementation commit only add documentation/evidence and preserve raw artifact bytes via .gitattributes; those receive separate helper checks.
