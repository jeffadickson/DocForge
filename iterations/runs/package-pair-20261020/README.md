# Controlled package-pair acceptance

Tested candidate source: `13bcf73d597df7a0ce35dbb9237e050165673219`.
Baseline source: `2c98fc8f7709c742e9401b557fc78af9687fad6a`.
Actual versions: `0.1.0-dev` and `0.1.0-dev.1`.

[GitHub run 39481193183](https://github.com/jeffadickson/DocForge/actions/runs/39481193183) passed on Windows Server 2025 and Ubuntu Linux. Each job passed 471 NUnit tests, zero failures, two historical-only skips; 13 Python evidence tests and the separate frozen historical audit passed. Both immutable two-version package steps passed.

The harness archives both committed source revisions, records package hashes and nuspec source metadata, isolates NuGet caches, compares installed payload bytes, and executes install A, upgrade B and downgrade A. At each stage native schema-1 build/preview succeeded, authored hashes stayed identical, a cross-version cold rebuild occurred, and warm reuse covered every page. Preview HTTP probing is not graceful-shutdown evidence.

Actual package hashes and full per-stage reports are retained with both package files in the run artifacts: Ubuntu artifact `12291701607`, Windows artifact `12290049049`. Each platform builds its own captured pair; this does not certify one universal binary or arbitrary released-version combinations. Artifacts expire January 18, 2027 under the configured retention.

The first local attempt failed on a verifier Windows long-path limitation, then the corrected local pair passed. Failed reports were retained under ignored build output and were not counted as acceptance. The final remote run uses both archived revisions and includes the long-path regression.

This record closes scoped issue #17. Browser/EPUB reading-system acceptance and capability roadmap #20 remain open. StrictDoc acceptance statuses and historical checkpoint reports are unchanged.
