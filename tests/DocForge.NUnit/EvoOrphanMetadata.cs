using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoOrphanMetadata
{
 [Test]public void InitialOrphanFieldDoesNotBecomeVisibleText(){var page=ReStructuredTextFrontend.Parse(SourceText.From("404.rst","404.rst",":orphan:\n\nMissing\n=======\n\nText."),new());Assert.That(page.IsOrphan,Is.True);Assert.That(MarkdownFrontend.Render(page),Does.Not.Contain(":orphan:"));var ordinary=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst","Title\n=====\n\n:orphan:"),new());Assert.That(ordinary.IsOrphan,Is.False);}
}
