using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EpubImagePolicy
{
 [Test]public async Task LocalImagesEnterEpubManifestWithAltText(){var p=new TestProject();p.Write("docs/picture.svg","<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"1\" height=\"1\"/>");p.Write("docs/index.md","# Home {#home}\n\n![An image](picture.svg)");p.Configure(c=>c["book"]=new System.Text.Json.Nodes.JsonObject{["title"]="Images",["chapters"]=new System.Text.Json.Nodes.JsonArray("index.md"),["epub"]=true});Assert.That((await p.Build()).Success,Is.True);string path=Path.Combine(p.Output,"_docforge/book/manual.epub");Assert.That(StaticPaths.ContentType(path),Is.EqualTo("application/epub+zip"));using var zip=System.IO.Compression.ZipFile.OpenRead(path);Assert.That(zip.Entries.Any(e=>e.FullName.StartsWith("OEBPS/images/",StringComparison.Ordinal)),Is.True);using var reader=new StreamReader(zip.GetEntry("OEBPS/c0.xhtml")!.Open());string chapter=reader.ReadToEnd();Assert.That(chapter,Does.Contain("alt=\"An image\""));}

}
