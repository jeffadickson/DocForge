using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class AssessmentLiteralScopes
{
 [Test]public void CodeExamplesDoNotBecomeExtensionFindings(){var p=new TestProject();p.Write("docs/example.md","# Example\n\n~~~rst\n.. unknown::\n:missing:`role`\n~~~");var result=MigrationAssessor.Assess(Path.Combine(p.Root,"docs"));Assert.That(result.Findings.Any(x=>x.Name=="unknown" || x.Name=="missing"),Is.False);}
 [Test]public void MystDirectiveFenceStaysUnknown(){var p=new TestProject();p.Write("docs/example.md","~~~{custom-directive}\ncontent\n~~~");var result=MigrationAssessor.Assess(Path.Combine(p.Root,"docs"));Assert.That(result.Findings.Any(x=>x.Name=="myst" && x.Classification=="unknown"),Is.True);}

}
