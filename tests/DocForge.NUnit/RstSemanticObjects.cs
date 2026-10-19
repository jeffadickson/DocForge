using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RstSemanticObjects
{
 [Test]public void RichObjectsEnterSharedSymbols(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("x.rst","/x.rst","Title\n=====\n\n.. _picture:\n\n.. figure:: image.png\n   :alt: Picture\n\n.. math:: x+y\n   :label: formula\n\n.. glossary::\n\n   engine\n      A builder.\n\n.. index:: engine"),d);foreach(string name in new[]{"picture","formula","engine"})Assert.That(page.LocalSymbols.Any(s=>s.Name==name),Is.True,name);Assert.That(MarkdownFrontend.Render(page),Does.Contain("role=\"math\""));}

}
