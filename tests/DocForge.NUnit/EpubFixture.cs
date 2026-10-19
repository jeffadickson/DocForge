using System.IO.Compression;using System.Xml.Linq;using DocForge.Tests;
namespace DocForge.NUnitTests;
public static class EpubFixture
{
 public static async Task<XDocument> Chapter(DocPage page)
 {
  var p=new TestProject();var b=p.Load();b=b with{Document=b.Document with{Config=b.Config with{Book=new("Book",[page.RelativePath],Epub:true)}}};
  string output=Path.Combine(p.Output,"_docforge/book");Directory.CreateDirectory(output);await EpubBook.WriteAsync(b,[page],output,CancellationToken.None);
  using var zip=ZipFile.OpenRead(Path.Combine(output,"manual.epub"));using var stream=zip.GetEntry("OEBPS/c0.xhtml")!.Open();return XDocument.Load(stream);
 }
}
