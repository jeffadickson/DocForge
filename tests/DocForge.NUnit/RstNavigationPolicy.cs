using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RstNavigationPolicy
{
 [Test]public void ToctreeKeepsExplicitReadingOrder(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("index.rst","/index.rst","Manual\n======\n\n.. toctree::\n   :maxdepth: 3\n   :caption: Contents\n\n   Second <second>\n   first"),d);Assert.That(page.SuggestedNavigation.Select(x=>x.Page),Is.EqualTo(new[]{"second.rst","first.rst"}));Assert.That(page.SuggestedNavigation[0].Title,Is.EqualTo("Second"));Assert.That(page.SuggestedNavigationDepth,Is.EqualTo(3));}
 [Test]public void InvalidDepthFails(){Expect.Error("DOC_NAV_DEPTH",()=>ReStructuredTextFrontend.Parse(SourceText.From("x.rst","/x.rst",".. toctree::\n   :maxdepth: 7\n\n   x"),new()));}

}
