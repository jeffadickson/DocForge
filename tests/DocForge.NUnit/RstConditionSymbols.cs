using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RstConditionSymbols
{
 [Test]public void DisabledBranchCannotRegisterGlossaryObjects(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("x.rst","/x.rst","Title\n=====\n\n.. only:: absent\n\n   .. glossary::\n\n      hidden\n         Hidden definition.\n\n.. only:: html\n\n   .. glossary::\n\n      visible\n         Visible definition."),d);Assert.That(page.LocalSymbols.Any(x=>x.Name=="hidden"),Is.False);Assert.That(page.LocalSymbols.Any(x=>x.Name=="visible"),Is.True);}

}
