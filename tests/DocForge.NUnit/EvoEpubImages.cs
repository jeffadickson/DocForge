using NUnit.Framework;
using DocForge.Tests;
using System.IO.Compression;
using System.Xml.Linq;
namespace DocForge.NUnitTests;
public sealed class EvoEpubImages
{
 [Test]public async Task QueryVariantsShareOneImage(){var p=new TestProject();p.Write("docs/index.md","# Home {#home}\n\n![first](pixel.svg?size=1)\n\n![second](pixel.svg?size=2)");p.Write("docs/pixel.svg","<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"1\" height=\"1\"/>");p.Configure(c=>c["book"]=new System.Text.Json.Nodes.JsonObject{["title"]="Images",["chapters"]=new System.Text.Json.Nodes.JsonArray("index.md"),["epub"]=true});Assert.That((await p.Build()).Success,Is.True);using var zip=ZipFile.OpenRead(Path.Combine(p.Output,"_docforge/book/manual.epub"));Assert.That(zip.Entries.Count(x=>x.FullName.StartsWith("OEBPS/images/",StringComparison.Ordinal)),Is.EqualTo(1));}
 [Test]public async Task ImageTitleStaysWithImage(){var p=new TestProject();p.Write("docs/index.md","# Home {#home}\n\n![pixel](pixel.svg \"Detailed title\")");p.Write("docs/pixel.svg","<svg xmlns=\"http://www.w3.org/2000/svg\"/>");p.Configure(c=>c["book"]=new System.Text.Json.Nodes.JsonObject{["title"]="Images",["chapters"]=new System.Text.Json.Nodes.JsonArray("index.md"),["epub"]=true});Assert.That((await p.Build()).Success,Is.True);using var zip=ZipFile.OpenRead(Path.Combine(p.Output,"_docforge/book/manual.epub"));using var stream=zip.GetEntry("OEBPS/c0.xhtml")!.Open();var image=XDocument.Load(stream).Descendants(XName.Get("img","http://www.w3.org/1999/xhtml")).Single();Assert.That((string?)image.Attribute("title"),Is.EqualTo("Detailed title"));}
}
