using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoImageAlignment
{
 [Test]public void AlignmentIsAClassNotAuthoredMarkup(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst",".. image:: image.png\n   :align: center\n   :alt: Diagram\n"),d);Assert.That(MarkdownFrontend.Render(page),Does.Contain("class=\"align-center\""));Expect.Error("DOC_RST_IMAGE_ALIGN",()=>RstImageAlignment.Attributes(new Dictionary<string,string>{{"align","center\" onclick=\"bad"}}));Assert.That(d.Items,Is.Empty);}
 [Test]public void FigureAlignmentKeepsCaptionAndTarget(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst",".. _diagram:\n\n.. figure:: image.png\n   :align: right\n   :alt: Diagram\n\n   Caption.\n"),d);string html=MarkdownFrontend.Render(page);Assert.That(html,Does.Contain("class=\"align-right\""));Assert.That(html,Does.Contain("Caption."));Assert.That(page.LocalSymbols.Any(x=>x.Name=="diagram"&&x.Kind=="figure"),Is.True);Assert.That(d.Items,Is.Empty);}
}
