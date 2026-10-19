using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EpubInlinePolicy
{
 [Test]public async Task FormattingAndLinksBecomeXhtml(){var page=MarkdownFrontend.Parse("x.md","/x.md","# Title\n\nA **strong** and *soft* `code` [link](https://example.test/).",new());page.Route="x.html";var doc=await EpubFixture.Chapter(page);Assert.That(doc.Descendants().Any(e=>e.Name.LocalName=="strong" && e.Value=="strong"),Is.True);Assert.That(doc.Descendants().Any(e=>e.Name.LocalName=="code" && e.Value=="code"),Is.True);Assert.That(doc.Descendants().Any(e=>e.Name.LocalName=="a" && (string?)e.Attribute("href")=="https://example.test/"),Is.True);}
 [Test]public async Task RawScriptsRemainReadableSource(){var page=MarkdownFrontend.Parse("x.md","/x.md","# Title\n\n<script>alert('x')</script>",new());page.Route="x.html";var doc=await EpubFixture.Chapter(page);Assert.That(doc.Descendants().Any(e=>e.Name.LocalName=="script"),Is.False);Assert.That(doc.ToString(),Does.Contain("&lt;script&gt;"));}

}
