using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class StaticDomainPolicy
{
 [Test]public void ModulesQualifyFunctionsAndOverloadsStayAmbiguous(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("api.rst","/api.rst","API\n===\n\n.. py:module:: sample\n\n.. py:function:: start(int value)\n\n.. py:function:: start(str text)"),d);Assert.That(page.LocalSymbols.Any(s=>s.Name=="sample.start(int value)"),Is.True);var index=new SymbolIndex(new(),d);index.RegisterLocalSymbols(page);Assert.That(index.Resolve("py","function","sample.start",new("x.rst",1,1)),Is.Null);Assert.That(d.Items.Select(x=>x.Code),Does.Contain("DOC_REF_AMBIGUOUS"));}

}
