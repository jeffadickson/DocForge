# Initial harness verification — 2026-10-21

Windows, pinned .NET SDK 10.0.402:

- Final bounded harness compiled with zero warnings/errors.
- Three original NUL-delimited seeds replayed successfully before instrumentation.
- SharpFuzz.CommandLine 2.3.0 instrumented the isolated Core assembly successfully.
- Final raw compiler and instrumenter files remain under
  build/fuzz/ee3a0db1f3ff4a6aa910e5185b053316/ (ignored local artifacts).
- Independent read-only peer review found isolation and input-allocation gaps in
  the initial draft; both were repaired and re-reviewed with no blocking findings.
- WSL probe found clang and dotnet, but no afl-fuzz engine. No coverage-guided
  campaign was run; no crash-discovery or coverage result is claimed.
- The ordinary verification graph and package gate were not rerun for this
  optional project. No product code or canonical requirement was changed by it.

The surrounding checkout has preexisting uncommitted requirement reopening and
mutation-run setup; this harness commit intentionally excludes that work.
