using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CliCapabilitiesCoverage
{
 [Test]public void CapabilitiesRetainBridgeNativeSeparation(){var p=new TestProject();string output=Path.Combine(p.Root,"scope.md");var result=CliCapture.Run("capabilities","--output",output,"--diagnostics","json");Assert.That(result.Exit,Is.Zero);Assert.That(result.Output,Does.Contain("whole-build"));Assert.That(File.ReadAllText(output),Does.Contain("native subset"));Assert.That(result.Output,Does.Contain("experimental"));}

}
