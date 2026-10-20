# Historical development workflows

The 150-pass and 300-pass iteration writers, checkpoint mutators and release-receipt scripts are retired. They exist in Git history at `c5b3283`; they are not commands for current development. Their journals, source captures and checkpoint artifacts remain unchanged.

Current verification is `./tools/development/verify.ps1 -Coverage`, or `dotnet msbuild build.proj -t:Verify -m -p:Coverage=true`. Its C# helper validates the frozen historical evidence against `c69ad6d532defccb58d4486ceb955e002897a57d`, separately from the current source/test results.

No Python implementation is needed for current build automation. The explicit upstream Sphinx bridge is a separate optional compatibility integration.
