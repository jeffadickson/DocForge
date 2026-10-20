using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoNamedReferences
{
 [Test]public void DefinitionsAreCollectedBeforeRendering(){var d=new DiagnosticBag();var result=RstPreparation.Prepare(SourceText.From("part.rst","part.rst","Sphinx_\n\n.. _Sphinx: https://www.sphinx-doc.org/"),d);Assert.That(result.NamedLinks["sphinx"],Is.EqualTo("https://www.sphinx-doc.org/"));Assert.That(result.Text,Does.Not.Contain(".. _Sphinx:"));Assert.That(d.Items,Is.Empty);}
 [Test]public void PhraseAndSimpleNamesResolve(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst","SPHINX_ and `Read the Docs`_.\n\n.. _Sphinx: https://sphinx.example/\n.. _Read the Docs: https://docs.example/"),d);Assert.That(page.Links.Select(x=>x.OriginalUrl),Is.EquivalentTo(new[]{"https://sphinx.example/","https://docs.example/"}));Assert.That(d.Items,Is.Empty);}
 [Test]public void AliasesResolveWithoutRecursingForever(){var d=new DiagnosticBag();var resolved=NamedReferences.Resolve(new Dictionary<string,string>{{"alias","target_"},{"target","https://example.test/"}},d,new("part.rst",1,1));Assert.That(resolved["alias"],Is.EqualTo("https://example.test/"));NamedReferences.Resolve(new Dictionary<string,string>{{"a","b_"},{"b","a_"}},d,new("part.rst",1,1));Assert.That(d.Items.Any(x=>x.Code=="DOC_RST_LINK_CYCLE"),Is.True);}
 [Test]public void MissingNameHasSourceLocation(){var d=new DiagnosticBag();ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst","Title\n=====\n\nMissing_"),d);var error=d.Items.Single(x=>x.Code=="DOC_RST_LINK_MISSING");Assert.That(error.Source!.Path,Is.EqualTo("part.rst"));Assert.That(error.Source.Line,Is.EqualTo(4));}
}
