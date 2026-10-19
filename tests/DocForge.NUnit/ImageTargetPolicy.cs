using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ImageTargetPolicy
{
 [Test]public async Task ImageCannotUseHtmlPageAsPayload(){var p=new TestProject();Assert.That((await p.Build()).Success,Is.True);string previous=p.OutputHashes();p.Write("docs/index.md","# Home {#home}\n\n![Bad](guide.md)");var result=await p.Build();Assert.That(result.Success,Is.False);Assert.That(result.Diagnostics.Select(x=>x.Code),Does.Contain("DOC_IMAGE_DOCUMENT"));Assert.That(p.OutputHashes(),Is.EqualTo(previous));}

}
