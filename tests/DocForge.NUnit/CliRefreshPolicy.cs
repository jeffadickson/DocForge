using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CliRefreshPolicy
{
 [Test]public void HttpRefreshIsRejectedBeforeDownload(){var p=new TestProject();string target=Path.Combine(p.Root,"remote.inv");var result=CliCapture.Run("refresh-input","--url","http://example.test/objects.inv","--output",target,"--diagnostics","json");Assert.That(result.Exit,Is.EqualTo(1));Assert.That(result.Output,Does.Contain("DOC_REFRESH_POLICY"));Assert.That(File.Exists(target),Is.False);}
 [Test]public void RefreshNeedsCompleteArguments(){var result=CliCapture.Run("refresh-input","--diagnostics","json");Assert.That(result.Exit,Is.EqualTo(1));Assert.That(result.Output,Does.Contain("DOC_REFRESH_ARGUMENT"));}

}
