using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class AssessmentUnknowns
{
 [Test]public void UnreadableScopesStayUnknown(){var p=new TestProject();File.WriteAllBytes(Path.Combine(p.Root,"docs/invalid.rst"),[255]);using(var stream=File.Create(Path.Combine(p.Root,"docs/large.rst")))stream.SetLength(4L*1024*1024+1);p.Write("docs/include.rst",".. include:: missing.rst");var value=MigrationAssessor.Assess(Path.Combine(p.Root,"docs"));foreach(string kind in new[]{"encoding","size"})Assert.That(value.Findings.Any(x=>x.Classification=="unknown" && x.Name==kind),Is.True,kind);Assert.That(value.Findings.Any(x=>x.Kind=="include" && x.Classification=="unknown"),Is.True);Assert.That(value.RuntimeCodeExecuted,Is.False);}

}
