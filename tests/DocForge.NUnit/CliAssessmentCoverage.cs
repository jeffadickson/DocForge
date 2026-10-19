using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CliAssessmentCoverage
{
 [Test]public void AssessmentWritesStaticFindings(){var p=new TestProject();p.Write("docs/conf.py","raise RuntimeError('must not execute')\nextensions=dynamic()");string output=Path.Combine(p.Root,"assessment.json");var result=CliCapture.Run("assess","--source",Path.Combine(p.Root,"docs"),"--output",output,"--diagnostics","json");Assert.That(result.Exit,Is.Zero,result.Output);Assert.That(File.Exists(output),Is.True);Assert.That(File.ReadAllText(output).ToLowerInvariant(),Does.Contain("unknown"));}

}
