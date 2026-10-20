using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoCodeBlocks
{
 [Test]public void CodeDedentRetainsCoordinates(){var d=new DiagnosticBag();var source=ReStructuredTextFrontend.Convert(SourceText.From("part.rst","part.rst",".. code-block:: text\n   :dedent: 4\n\n       value\n"),d);var line=source.Lines.Single(x=>x.Text=="value");Assert.That(line.Line,Is.EqualTo(4));Assert.That(line.ColumnOffset,Is.EqualTo(7));}
 [Test]public void NamedCodeBlockHasResolvableLabel(){var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst",".. code-block:: csharp\n   :name: startup\n\n   Run();"),new());var target=page.LocalSymbols.Single(x=>x.Name=="startup");Assert.That(target.Anchor,Is.EqualTo("code-startup"));Assert.That(MarkdownFrontend.Render(page),Does.Contain("id=\"code-startup\""));}
}
