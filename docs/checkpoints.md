# Acceptance checkpoints

The active 150-pass run executes acceptance tests only at passes 50, 100 and 150. Compile checks may run between checkpoints; compilation does not execute the test runner.

Run the scheduled checkpoint from PowerShell:

~~~powershell
./tools/development/checkpoint.ps1 -Number 50
~~~

Use 100 or 150 only when that pass is current. The runner records the tested source commit, local platform, case outcomes and requirement associations in iterations/checkpoints/. Temporary projects, child-process logs and packaged artifacts stay under build/.

A failed checkpoint must be repaired and rerun before the next implementation pass. Corrections belong to the same checkpoint and do not inflate the 150-pass count. A passing case is scoped to the behavior and platform it exercised; it does not automatically verify every acceptance clause of an associated requirement.
