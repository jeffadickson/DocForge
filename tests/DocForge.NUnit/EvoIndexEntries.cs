using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoIndexEntries
{
 [Test]public void PairEntriesPublishBothOrders(){var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst",".. index:: pair: module; path"),new());Assert.That(page.LocalSymbols.Select(x=>x.Name),Is.EqualTo(new[]{"module; path","path; module"}));Assert.That(page.LocalSymbols.Select(x=>x.Anchor).Distinct().Count(),Is.EqualTo(2));Assert.That(page.LocalSymbols.All(x=>x.Source.Line==1),Is.True);}
 [Test]public void TripleTermsRotateAsDocumented(){Assert.That(IndexTerms.Expand("triple: module; search; path"),Is.EqualTo(new[]{"module; search path","search; path, module","path; module search"}));Expect.Error("DOC_INDEX_ENTRY",()=>IndexTerms.Expand("triple: only; two"));Expect.Error("DOC_INDEX_ENTRY",()=>IndexTerms.Expand("pair: first;"));}
 [Test]public void ShorthandEntriesAreIndependent(){Assert.That(IndexTerms.Expand("alpha, beta, ,gamma"),Is.EqualTo(new[]{"alpha","beta","gamma"}));Assert.That(IndexTerms.Expand("single: one, two"),Is.EqualTo(new[]{"one, two"}));}
}
