# NUnit, Coverlet and ReportGenerator

The second development run lives in iterations/runs/coverage-20261018. The first run and its checkpoints remain intact. Each new iteration records a real change; implementation commits group ten iterations. Tests execute only at 50, 100 and 150, with repairs rerun at the same checkpoint.

Restore development dependencies with dotnet restore DocForge.slnx and dotnet tool restore. The NUnit adapter uses VSTest; Coverlet's collector is not enabled through Microsoft Testing Platform. Versions are pinned in tests/DocForge.NUnit/DocForge.NUnit.csproj and .config/dotnet-tools.json. These tools do not ship in the native CLI package.

Run tools/development/coverage-checkpoint.ps1 -Number 150 when that checkpoint is current. The script requires a committed source batch, builds Release, executes NUnit, collects Cobertura/OpenCover, generates ReportGenerator HTML/JSON/text, and records the exact source commit and tree. Test runs are not part of ordinary compilation.

All existing acceptance cases remain exposed individually through NUnit. New fixtures cover real behavior and failure boundaries. Reports preserve skips and failed attempts. Overall managed coverage is not proof of every requirement, Python subprocess coverage, a real Sphinx manual migration, or Linux acceptance. Read the generated SUMMARY.md and raw evidence for actual measurements.

Book EPUB support now retains inline text formatting, links, images, semantic anchors and scoped chapter languages. Raw interactive HTML retains an explicit readable-source fallback; this remains a limited adapter rather than visual parity.
