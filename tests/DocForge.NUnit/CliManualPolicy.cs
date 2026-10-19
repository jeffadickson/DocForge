using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CliManualPolicy
{
 [Test]public void VerifyRequiresManifest(){var p=new TestProject();var result=CliCapture.Run("verify-manual","--config",p.ConfigPath,"--diagnostics","json");Assert.That(result.Exit,Is.EqualTo(1));Assert.That(result.Output,Does.Contain("DOC_CLI_MANIFEST"));}
 [Test]public void MalformedManifestIsStructured(){var p=new TestProject();p.Write("bad.json","{}");var result=CliCapture.Run("verify-manual","--config",p.ConfigPath,"--manifest",Path.Combine(p.Root,"bad.json"),"--diagnostics","json");Assert.That(result.Exit,Is.EqualTo(1));Assert.That(result.Output,Does.Contain("DOC_MANIFEST_SCHEMA"));Assert.That(Directory.Exists(p.Output),Is.False);}

}
