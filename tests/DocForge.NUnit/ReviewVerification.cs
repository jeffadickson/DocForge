using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ReviewVerification
{
 [Test] public async Task SourceCaptureDetectsChangedInputs()
 {
  var p=new TestProject();
  p.Write("tools/development/verification.py",File.ReadAllText(Path.Combine(Suite.Root,"tools/development/verification.py")));
  foreach(string name in new[]{"DocForge.slnx","Directory.Build.props","global.json","README.md","THIRD-PARTY-NOTICES.txt"})p.Write(name,"fixture");
  p.Write("src/input.txt","before");
  string script=Path.Combine(p.Root,"tools/development/verification.py"),report=Path.Combine(p.Root,"verification");
  var capture=await ProcessRunner.Run("python",p.Root,[script,"capture",report]);Assert.That(capture.ExitCode,Is.Zero,capture.Error);
  Assert.That((await ProcessRunner.Run("python",p.Root,[script,"check",report])).ExitCode,Is.Zero);
  p.Write("src/input.txt","after");
  Assert.That((await ProcessRunner.Run("python",p.Root,[script,"check",report])).ExitCode,Is.Not.Zero);
 }
 [TestCase("Error")][TestCase("Aborted")]
 public async Task AbnormalResultsCannotPass(string outcome)
 {
  var p=new TestProject();p.Write("evidence/inputs.json","{\"sourceParent\":\"fixture\",\"files\":{}}");
  p.Write("evidence/results.trx","<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\"><Results><UnitTestResult outcome=\"Passed\"/><UnitTestResult outcome=\""+outcome+"\"/></Results><ResultSummary outcome=\"Completed\"/></TestRun>");
  var result=await ProcessRunner.Run("python",p.Root,[Path.Combine(Suite.Root,"tools/development/verification.py"),"report",Path.Combine(p.Root,"evidence")]);
  Assert.That(result.ExitCode,Is.Not.Zero);Assert.That(File.ReadAllText(Path.Combine(p.Root,"evidence/verification.json")),Does.Contain("\"outcome\": \"failed\""));
 }
 [Test] public void CiUsesIndependentEvidenceInsteadOfHistoricalAudit()
 {
  string workflow=File.ReadAllText(Path.Combine(Suite.Root,".github/workflows/acceptance.yml"));
  Assert.That(workflow,Does.Contain("verify.ps1 -Coverage"));
  Assert.That(workflow,Does.Not.Contain("evolution-checkpoint.ps1"));
  string script=File.ReadAllText(Path.Combine(Suite.Root,"tools/development/verify.ps1"));
  Assert.That(script,Does.Not.Contain("evolution_audit.py"));
  Assert.That(script,Does.Contain("DOCFORGE_RUN_DIR='independent'"));
 }
 [TestCase("Aborted")][TestCase("Error")]
 public async Task AbnormalRunSummaryCannotPassEvenWhenCasesPassed(string outcome){
  var p=new TestProject();p.Write("evidence/inputs.json","{\"sourceParent\":\"fixture\",\"files\":{}}");
  p.Write("evidence/results.trx","<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\"><Results><UnitTestResult outcome=\"Passed\"/></Results><ResultSummary outcome=\""+outcome+"\"/></TestRun>");
  var result=await ProcessRunner.Run("python",p.Root,[Path.Combine(Suite.Root,"tools/development/verification.py"),"report",Path.Combine(p.Root,"evidence")]);Assert.That(result.ExitCode,Is.Not.Zero);string report=File.ReadAllText(Path.Combine(p.Root,"evidence/verification.json"));Assert.That(report,Does.Contain("\"outcome\": \"failed\""));Assert.That(report,Does.Contain("\"resultSummaryOutcome\": \""+outcome+"\""));
 }
}
