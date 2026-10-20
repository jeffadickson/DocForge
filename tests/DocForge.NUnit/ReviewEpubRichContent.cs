using NUnit.Framework;
using DocForge.Tests;
using System.Xml.Linq;
namespace DocForge.NUnitTests;
public sealed class ReviewEpubRichContent
{
 [Test]public async Task RestGlossaryDefinitionsStayAtTheirAnchors(){
  var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("x.rst","/x.rst","Manual\n======\n\n.. glossary::\n\n   CLI\n   command-line interface\n      A **terminal** interface."),d);page.Route="x.html";Assert.That(d.Items,Is.Empty);var doc=await EpubFixture.Chapter(page);XNamespace x="http://www.w3.org/1999/xhtml";var dl=doc.Descendants(x+"dl").Single();Assert.That(dl.Elements(x+"dt").Count(),Is.EqualTo(2));Assert.That(dl.Element(x+"dd")!.Value,Does.Contain("terminal interface"));Assert.That(dl.Descendants(x+"strong").Single().Value,Is.EqualTo("terminal"));Assert.That(doc.Descendants().Count(e=>(string?)e.Attribute("id")=="term-cli"),Is.EqualTo(1));
 }
 [Test]public void DetailsFallbackShowsAlternativesAndDiscardsExecutableAttributes(){
  var nodes=EpubHtml.Convert("<details open><summary>Linux</summary><p id='install' onclick='run()'>Install</p></details><script>alert(1)</script>",s=>s,new Dictionary<string,string>());var body=new XElement("body",nodes);Assert.That(body.Descendants().Any(e=>e.Name.LocalName=="details"||e.Name.LocalName=="script"),Is.False);Assert.That(body.Value,Does.Contain("Linux"));Assert.That(body.Descendants().Attributes("onclick"),Is.Empty);Assert.That(body.ToString(),Does.Contain("&lt;script&gt;"));
 }
 [Test]public async Task RestFiguresAndFootnotesRemainInReadingFlow(){
  var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("x.rst","/x.rst","Manual\n======\n\nA note [1]_.\n\n.. [1] Note content.\n\n.. _figure-one:\n\n.. figure:: https://example.test/image.png\n   :alt: Diagram\n\n   A **caption**."),d);page.Route="x.html";Assert.That(d.Items,Is.Empty);var doc=await EpubFixture.Chapter(page);XNamespace x="http://www.w3.org/1999/xhtml",epub="http://www.idpf.org/2007/ops";var figure=doc.Descendants(x+"figure").Single();Assert.That((string?)figure.Attribute("id"),Is.EqualTo("figure-one"));Assert.That(figure.Value,Does.Contain("caption"));Assert.That(figure.Descendants(x+"a").Any(e=>(string?)e.Attribute("href")=="https://example.test/image.png"),Is.True);Assert.That(doc.Descendants(x+"a").Any(e=>(string?)e.Attribute(epub+"type")=="noteref"),Is.True);Assert.That(doc.Descendants().Any(e=>(string?)e.Attribute(epub+"type")=="footnote"),Is.True);
 }
 [Test]public void ExecutableLinkSchemesAreRejected(){Assert.Throws<DocForgeException>(()=>EpubHtml.Convert("<a href='javascript:alert(1)'>Bad</a>",s=>s,new Dictionary<string,string>()).ToArray());}
}
