using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoAssessmentSyntax
{
 [Test]public void StaticCoverageNamesStayBounded(){var p=new TestProject();p.Write("docs/assessment.rst",".. versionadded:: 1.0\n\n   New.\n\n.. confval:: setting\n\n   :abbr:`API (interface)`\n");var report=MigrationAssessor.Assess(p.Root);Assert.That(report.Findings.Any(x=>x.Name=="versionadded"&&x.Classification=="supported"),Is.True);Assert.That(report.Findings.Any(x=>x.Name=="confval"&&x.Classification=="supported"),Is.True);Assert.That(report.RuntimeCodeExecuted,Is.False);Assert.That(report.GuaranteesBuild,Is.False);}
}
