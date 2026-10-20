using NUnit.Framework;
using DocForge.Tests;
using System.IO.Compression;
using System.Xml.Linq;
namespace DocForge.NUnitTests;
public sealed class EvoEpubIdentity
{
 static string Identity(TestProject p){using var zip=ZipFile.OpenRead(Path.Combine(p.Output,"_docforge/book/manual.epub"));using var stream=zip.GetEntry("OEBPS/package.opf")!.Open();return XDocument.Load(stream).Descendants(XName.Get("identifier","http://purl.org/dc/elements/1.1/")).Single().Value;}
 [Test]public async Task BookTitleChangesIdentity(){var p=new TestProject();void Title(string title)=>p.Configure(c=>c["book"]=new System.Text.Json.Nodes.JsonObject{["title"]=title,["chapters"]=new System.Text.Json.Nodes.JsonArray("index.md","guide.md"),["epub"]=true});Title("First");Assert.That((await p.Build()).Success,Is.True);string before=Identity(p);Title("Second");Assert.That((await p.Build()).Success,Is.True);Assert.That(Identity(p),Is.Not.EqualTo(before));}
 [Test]public async Task LocalCheckoutPathsDoNotChangeBookIdentity(){var p=new TestProject();p.Configure(c=>c["book"]=new System.Text.Json.Nodes.JsonObject{["title"]="Scoped",["chapters"]=new System.Text.Json.Nodes.JsonArray("index.md"),["epub"]=true});var page=MarkdownFrontend.Parse("index.md","index.md","# Stable",new());page.Route="index.html";string first=Path.Combine(p.Root,"first"),second=Path.Combine(p.Root,"second");Directory.CreateDirectory(first);Directory.CreateDirectory(second);page.Scope=new("shared","1","en","C:/one/checkout","shared");await EpubBook.WriteAsync(p.Load(),[page],first,CancellationToken.None);page.Scope=page.Scope with{Root="D:/another/checkout"};await EpubBook.WriteAsync(p.Load(),[page],second,CancellationToken.None);string Read(string folder){using var zip=ZipFile.OpenRead(Path.Combine(folder,"manual.epub"));using var stream=zip.GetEntry("OEBPS/package.opf")!.Open();return XDocument.Load(stream).Descendants(XName.Get("identifier","http://purl.org/dc/elements/1.1/")).Single().Value;}Assert.That(Read(first),Is.EqualTo(Read(second)));}
}
