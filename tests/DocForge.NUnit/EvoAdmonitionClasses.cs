using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoAdmonitionClasses
{
 [Test]public void AuthoredClassKeepsNestedContent(){var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst",".. note::\n   :class: release-important\n\n   **Read** this."),new());string html=MarkdownFrontend.Render(page);Assert.That(html,Does.Contain("admonition note release-important"));Assert.That(html,Does.Contain("<strong>Read</strong>"));Expect.Error("DOC_RST_CLASS",()=>RstCssClasses.Read("bad\" onclick=\"x"));}
}
