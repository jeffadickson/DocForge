# Evolution workflow

Apply authored changes with evolution_passes.py. Run evolution-checkpoint.ps1 only at the current multiple-of-25 boundary. It compiles once per checkpoint attempt; tests and coverage run at multiples of 50. Repairs remain at the same boundary. Commit only after verification passes.

CI uses -Number 300 -SkipCommit and retains its actual artifacts for Windows/Linux review. A configured CI matrix is not proof of a platform result. The final audit runs after the final local commit and before the normal push. Development evidence and fixture inputs are not native runtime dependencies.
