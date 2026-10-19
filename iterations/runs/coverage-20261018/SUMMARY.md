# NUnit coverage run

150 new iterations; local implementation commits every 10 iterations. Tests only at 50, 100 and 150, including same-checkpoint repair reruns.

| Checkpoint | Passed | Failed | Skipped | Coverlet lines | Coverlet branches | Source |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| 50 | 131 | 0 | 1 | 81.75% | 56.58% | 29ef979 |
| 100 | 207 | 0 | 1 | 93.16% | 70.61% | b858058ee2f0 |
| 150 | 253 | 0 | 1 | 95.20% | 75.17% | a1db3fa5ab2c |

NUnit results, raw Coverlet XML and ReportGenerator summaries accompany the checkpoint reports. HTML reports remain under the recorded build/coverage-run attempt directories. Raw Coverlet and ReportGenerator may normalize branch totals differently; both measurements are retained.

Scope: local managed DocForge.Core and DocForge.Cli assemblies. The Python subprocess, native OS operations and separately launched CLI binaries are tested behaviorally, not credited as instrumented managed coverage. A skipped Windows symlink privilege case remains a platform gap. Linux awaits its own CI evidence. Synthetic corpus tests do not satisfy the real-manual gate.
