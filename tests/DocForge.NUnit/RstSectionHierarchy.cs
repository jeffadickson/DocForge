using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RstSectionHierarchy
{
 [Test]public void OverlineAndUnderlineHaveDistinctRanks(){var d=new DiagnosticBag();var p=ReStructuredTextFrontend.Parse(SourceText.From("x.rst","/x.rst","=====\nTitle\n=====\n\nChild\n====="),d);Assert.That(p.Headings.Select(h=>h.Level),Is.EqualTo(new[]{1,2}));}
 [Test]public void LiteralParagraphNeverParsesMarkup(){var d=new DiagnosticBag();var p=ReStructuredTextFrontend.Parse(SourceText.From("x.rst","/x.rst","Example::\n\n   **literal**\n   .. unknown:: test"),d);Assert.That(MarkdownFrontend.Render(p),Does.Contain("**literal**"));Assert.That(d.Items,Is.Empty);}

}
