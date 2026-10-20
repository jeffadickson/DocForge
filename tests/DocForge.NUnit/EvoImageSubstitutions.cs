using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoImageSubstitutions
{
 [Test]public void RemoteBadgeHasSemanticImage(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst","|Build|\n\n.. |Build| image:: https://example.test/status.svg\n   :alt: Build status\n"),d);Assert.That(page.Links.Single().Node.IsImage,Is.True);Assert.That(MarkdownFrontend.Plain(page.Links.Single().Node),Is.EqualTo("Build status"));Assert.That(d.Items,Is.Empty);}
 [Test]public void LinkedBadgeHasBothDestinations(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst","|Build|\n\n.. |Build| image:: https://example.test/status.svg\n   :target: https://example.test/build\n   :alt: Build\n"),d);Assert.That(page.Links.Count,Is.EqualTo(2));Assert.That(page.Links.Any(x=>!x.Node.IsImage&&x.OriginalUrl=="https://example.test/build"),Is.True);Assert.That(d.Items,Is.Empty);}
}
