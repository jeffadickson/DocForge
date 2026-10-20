using NUnit.Framework;
using DocForge.Tests;
using System.Text.Json.Nodes;
using System.IO.Compression;
using System.Xml.Linq;
namespace DocForge.NUnitTests;
public sealed class ReviewEpubClosure
{
 [TestCase("guide.md")][TestCase("attachment.txt")][TestCase("//example.test/guide")]
 public async Task OmittedResourcesFailBeforePublication(string target){
  var p=new TestProject();Assert.That((await p.Build()).Success,Is.True);string before=p.OutputHashes();p.Write("docs/attachment.txt","download");p.Write("docs/index.md","# Home\n\n[Resource]("+target+")");p.Configure(c=>c["book"]=new JsonObject{["title"]="Book",["chapters"]=new JsonArray("index.md"),["epub"]=true});
  var result=await p.Build();Assert.That(result.Success,Is.False);Assert.That(result.Diagnostics.Any(d=>d.Code=="DOC_EPUB_RESOURCE"),Is.True);Assert.That(p.OutputHashes(),Is.EqualTo(before));
 }
 [Test]public async Task SelectedChapterLinksWithQueryReachPackagedXhtml(){
  var p=new TestProject();p.Write("docs/index.md","# Home\n\n[Chapter](guide.md?view=book#topic)\n\n![Diagram](image.svg)");p.Write("docs/image.svg","<svg></svg>");p.Write("docs/guide.md","# Topic {#topic}");p.Configure(c=>c["book"]=new JsonObject{["title"]="Book",["chapters"]=new JsonArray("index.md","guide.md"),["epub"]=true});Assert.That((await p.Build()).Success,Is.True);
  using var zip=ZipFile.OpenRead(Path.Combine(p.Output,"_docforge/book/manual.epub"));using var stream=zip.GetEntry("OEBPS/c0.xhtml")!.Open();var doc=XDocument.Load(stream);Assert.That(doc.Descendants().Any(e=>e.Name.LocalName=="a" && (string?)e.Attribute("href")=="c1.xhtml?view=book#topic"),Is.True);foreach(var a in doc.Descendants().Where(e=>e.Name.LocalName=="a")){string href=(string?)a.Attribute("href")??"";if(href.StartsWith("images/",StringComparison.Ordinal))Assert.That(zip.GetEntry("OEBPS/"+href),Is.Not.Null);Assert.That(href,Does.Not.StartWith("/image.svg"));}
 }
}
