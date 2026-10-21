using NUnit.Framework;
using DocForge.Tests;
using DocForge.Build;
namespace DocForge.NUnitTests;
public sealed class ReviewVerification
{
 [Test] public void CancelledBuildCommandNeverLaunches(){using var token=new CancellationTokenSource();token.Cancel();Assert.ThrowsAsync<OperationCanceledException>(async()=>await Commands.Run(Suite.Root,"absent-build-command",[],token.Token));}
 [Test] public void RequirementViewsSurviveCheckoutNewlineConversion(){
  var p=new TestProject();foreach(string relative in new[]{"requirements/docforge.sdoc","requirements/archive/baseline-r5.json","requirements/requirements.json","requirements/register.md","docs/developer-manual.md","docs/requirements-traceability.md"})p.Write(relative,File.ReadAllText(Path.Combine(Suite.Root,relative)).Replace("\r\n","\n").Replace("\n","\r\n"));
  // This fixture tests generated-view newline portability; Verified evidence has its own guard cases.
  string canonical=Path.Combine(p.Root,"requirements/docforge.sdoc");File.WriteAllText(canonical,File.ReadAllText(canonical).Replace("STATUS: Verified","STATUS: Proposed"));
  Requirements.Execute(p.Root,true);
  foreach(string relative in new[]{"requirements/docforge.sdoc","requirements/requirements.json","requirements/register.md","docs/requirements-traceability.md"}){string path=Path.Combine(p.Root,relative);File.WriteAllText(path,File.ReadAllText(path).Replace("\r\n","\n").Replace("\n","\r\n"));}
  Requirements.Execute(p.Root,false);
 }
 [Test] public void SourceCaptureDetectsChangedInputs()
 {
  var p=new TestProject();p.Write("src/input.txt","before");
  Commands.Git(p.Root,"init");
  string report=Path.Combine(p.Root,"verification");
  // Input equality is independent of Git identity; the outer verifier captures the actual parent.
  Data.Write(Path.Combine(report,"inputs.json"),new{sourceParent="fixture",files=Verification.Inputs(p.Root)});
  Verification.Check(p.Root,report);p.Write("src/input.txt","after");
  Assert.Throws<InvalidDataException>(()=>Verification.Check(p.Root,report));
 }
 [TestCase("Error")][TestCase("Aborted")]
 public void AbnormalResultsCannotPass(string outcome)
 {
  var p=new TestProject();p.Write("evidence/inputs.json","{\"sourceParent\":\"fixture\",\"files\":{}}");
  p.Write("evidence/results.trx","<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\"><Results><UnitTestResult outcome=\"Passed\"/><UnitTestResult outcome=\""+outcome+"\"/></Results><ResultSummary outcome=\"Completed\"/></TestRun>");
  Assert.That(Verification.Report(Path.Combine(p.Root,"evidence")),Is.EqualTo(1));Assert.That(File.ReadAllText(Path.Combine(p.Root,"evidence/verification.json")),Does.Contain("\"outcome\": \"failed\""));
 }
 [Test] public void CiIsManualAndLocalGraphIsParallel()
 {
  string workflow=File.ReadAllText(Path.Combine(Suite.Root,".github/workflows/acceptance.yml"));
  Assert.That(workflow,Does.Contain("on: [workflow_dispatch]"));Assert.That(workflow,Does.Contain("verify.ps1 -Coverage"));
  string graph=File.ReadAllText(Path.Combine(Suite.Root,"build.proj"));Assert.That(graph,Does.Contain("BuildInParallel=\"true\""));
  string jobs=File.ReadAllText(Path.Combine(Suite.Root,"tools/build-job.proj"));Assert.That(jobs,Does.Contain("DOCFORGE_RUN_DIR=independent"));
  Assert.That(File.ReadAllText(Path.Combine(Suite.Root,"tools/development/verify.ps1")),Does.Not.Contain("DOTNET_PROCESSOR_COUNT"));
 }
 [TestCase("Aborted")][TestCase("Error")]
 public void AbnormalRunSummaryCannotPassEvenWhenCasesPassed(string outcome){
  var p=new TestProject();p.Write("evidence/inputs.json","{\"sourceParent\":\"fixture\",\"files\":{}}");
  p.Write("evidence/results.trx","<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\"><Results><UnitTestResult outcome=\"Passed\"/></Results><ResultSummary outcome=\""+outcome+"\"/></TestRun>");
  Assert.That(Verification.Report(Path.Combine(p.Root,"evidence")),Is.EqualTo(1));Assert.That(File.ReadAllText(Path.Combine(p.Root,"evidence/verification.json")),Does.Contain("\"resultSummaryOutcome\": \""+outcome+"\""));
 }
}
