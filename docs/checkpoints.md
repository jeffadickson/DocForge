# Acceptance checkpoints

The 150-pass schedule and its test runs at 50, 100 and 150 are historical evidence, retained in iterations/checkpoints/. The later coverage and evolution runs are likewise frozen. Their iteration writers and checkpoint mutation scripts have been retired; Git history at `c5b3283` preserves their original implementations.

For current changes use:

~~~powershell
./tools/development/verify.ps1 -Coverage
~~~

The C#/MSBuild graph compiles, runs independent checks and NUnit/Coverlet, records current source hashes and generates ReportGenerator output under a unique build/verification directory. It does not rewrite historical checkpoints. See [building](building.md) for worker budgets, the dependency graph and manual CI.

A passing case is scoped to the behavior and platform exercised; it does not automatically verify every acceptance clause of an associated requirement. Historical failures, repairs, skips and checkpoint identities are preserved.
