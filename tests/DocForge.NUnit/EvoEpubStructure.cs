using NUnit.Framework;
using DocForge.Tests;
using System.IO.Compression;
using System.Xml.Linq;
namespace DocForge.NUnitTests;
public sealed class EvoEpubStructure
{
 static readonly XNamespace X="http://www.w3.org/1999/xhtml";
 static async Task<XDocument> Chapter(string text){var p=new TestProject();p.Write("docs/index.md","# Home {#home}\n\n"+text);p.Configure(c=>c["book"]=new System.Text.Json.Nodes.JsonObject{["title"]="Book",["chapters"]=new System.Text.Json.Nodes.JsonArray("index.md"),["epub"]=true});var result=await p.Build();Assert.That(result.Success,Is.True,string.Join("\n",result.Diagnostics));using var zip=ZipFile.OpenRead(Path.Combine(p.Output,"_docforge/book/manual.epub"));using var stream=zip.GetEntry("OEBPS/c0.xhtml")!.Open();return XDocument.Load(stream);}
 [Test]public async Task CodeAndEmphasisRetainSemanticElements(){var doc=await Chapter("A **strong** statement.\n\n```text\ncode\n```");Assert.That(doc.Descendants(X+"strong").Single().Value,Is.EqualTo("strong"));Assert.That(doc.Descendants(X+"pre").Single().Value,Does.Contain("code"));}
 [Test]public async Task NestedListsRemainNested(){var doc=await Chapter("* one\n  * nested\n* two");var outer=doc.Descendants(X+"ul").First();Assert.That(outer.Elements(X+"li").Count(),Is.EqualTo(2));Assert.That(outer.Elements(X+"li").First().Descendants(X+"ul").Count(),Is.EqualTo(1));}
 [Test]public async Task OrderedListsKeepStartNumber(){var doc=await Chapter("7. seven\n8. eight");Assert.That((string?)doc.Descendants(X+"ol").Single().Attribute("start"),Is.EqualTo("7"));Assert.That(doc.Descendants(X+"li").Count(),Is.EqualTo(2));}
 [Test]public async Task BlockquotesKeepTheirParagraphs(){var doc=await Chapter("> quoted **contract**\n\nOutside.");var quote=doc.Descendants(X+"blockquote").Single();Assert.That(quote.Descendants(X+"strong").Single().Value,Is.EqualTo("contract"));Assert.That(quote.Value,Does.Not.Contain("Outside."));}
 [Test]public async Task ThematicBreakIsAnElement(){var doc=await Chapter("before\n\n---\n\nafter");Assert.That(doc.Descendants(X+"hr").Count(),Is.EqualTo(1));Assert.That(doc.Root!.Value,Does.Contain("before"));Assert.That(doc.Root.Value,Does.Contain("after"));}
 [Test]public async Task TablesKeepHeaderAndBodyCells(){var doc=await Chapter("| Name | Value |\n| --- | --- |\n| item | **detail** |");Assert.That(doc.Descendants(X+"th").Select(x=>x.Value),Is.EqualTo(new[]{"Name","Value"}));Assert.That(doc.Descendants(X+"td").Count(),Is.EqualTo(2));Assert.That(doc.Descendants(X+"td").Last().Descendants(X+"strong").Single().Value,Is.EqualTo("detail"));}
 [Test]public async Task FootnoteReferencesReachTheirBody(){var doc=await Chapter("A note[^one].\n\n[^one]: Footnote **content**.");var link=doc.Descendants(X+"sup").Single().Element(X+"a")!;string id=((string)link.Attribute("href")!)[1..];Assert.That(doc.Descendants().Single(x=>(string?)x.Attribute("id")==id).Value,Does.Contain("Footnote content."));}
}
