using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoHeadingMarkup
{
 [Test]public void NamedLinksAndReplacementsKeepHeadingSemantics(){var d=new DiagnosticBag();var config=new BuildConfig{Replacements=new Dictionary<string,string>{{"product","DocForge"}}};var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst","|product| and `Docs`_\n==================================================\n\n.. _Docs: https://example.test/"),d,config);Assert.That(page.Title,Is.EqualTo("DocForge and Docs"));Assert.That(page.Links.Single().OriginalUrl,Is.EqualTo("https://example.test/"));Assert.That(page.Links.Single().Source.Line,Is.EqualTo(1));Assert.That(d.Items,Is.Empty);}
}
