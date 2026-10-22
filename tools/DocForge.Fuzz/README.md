# Optional CLI fuzzing

This opt-in project uses pinned SharpFuzz 2.3.0. It is intentionally outside
DocForge.slnx and the normal MSBuild graph. Native builds need no fuzzing engine.

From the repository root, with the pinned SDK on PATH and DOTNET_ROOT set:

```powershell
./tools/DocForge.Fuzz/prepare.ps1
# Prepare a separate instrumented copy for an external AFL campaign:
./tools/DocForge.Fuzz/prepare.ps1 -Instrument
```

Each invocation creates a GUID directory under build/fuzz, builds there, and
replays the three seeds before optional instrumentation. It only instruments the
Core DLL beside that run's harness, never normal build or verification binaries.
Keep that entire directory with campaign findings to preserve the exact binary.

For AFL on Linux/WSL, install the engine separately following the
[SharpFuzz upstream instructions](https://github.com/Metalnem/sharpfuzz).
From the repository root, using the printed instrumented binary directory:

```sh
afl-fuzz -i tools/DocForge.Fuzz/seeds/cli -o "$RUN/findings" -- dotnet "$BINARY/DocForge.Fuzz.dll"
```

Set BINARY to that directory and RUN to its unique run directory. Never reuse a
findings directory between independent campaigns. Apply engine time/memory limits
appropriate to the .NET runtime. The launcher prepares binaries; it does not start
an unbounded campaign. AFL requires Linux/WSL; this entry point uses SharpFuzz's
out-of-process AFL protocol, not the libFuzzer protocol.

Inputs are strict UTF-8, with NUL bytes separating arguments. An empty file means
zero arguments. Whitespace is preserved. Invalid UTF-8 is rejected at the harness
boundary. Only documented DocForgeException rejections are caught; unexpected
exceptions remain crashes. This target calls CommandLine.Parse only: it does not
execute commands, load configuration, render documents or publish output.

Replay a finding against an **uninstrumented** build prepared by the first command:

```sh
dotnet "$BINARY/DocForge.Fuzz.dll" --replay path/to/finding
```

Retain the original finding, minimize it, then add an NUnit regression asserting
its exact expected behavior. Replay success only establishes absence of an
unexpected exception for those bytes; it proves neither semantic correctness nor
coverage. Seed replay and instrumentation are smoke checks, not a fuzz campaign.
No requirement status changes follow from this harness alone.

The harness rejects inputs over 64 KiB before decoding; this bounds allocations
even during replay. Configure the engine maximum input size to 65536 bytes.
Oversize and invalid-UTF-8 replays reach only the harness boundary.

The preparation launcher requires PowerShell 7 (pwsh).
