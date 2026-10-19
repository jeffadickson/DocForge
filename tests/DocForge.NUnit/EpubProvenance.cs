using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EpubProvenance
{
 [Test]public async Task IncludedHeadingsKeepTheirAnchor(){var source=SourceText.From("index.rst","/index.rst",".. _target:\n\nHeading\n=======");source=source with{Lines=source.Lines.Select(l=>l with{Path="included.rst",Line=l.Line+40}).ToArray()};var page=ReStructuredTextFrontend.Parse(source,new());page.Route="index.html";var doc=await EpubFixture.Chapter(page);Assert.That(doc.Descendants().Any(e=>(string?)e.Attribute("id")=="target"),Is.True);}

}
