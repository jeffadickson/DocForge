using System.IO.Compression;
using System.Text.Json.Nodes;
using System.Xml.Linq;
namespace DocForge.Tests;
public static class BookCases
{
 public static void Register()
 {
  Suite.AddAsync("book outputs retain configured chapter order and deterministic EPUB bytes",["DOC-023","DOC-105"],async()=>{
   var p=new TestProject(); p.Configure(c=>c["book"]=new JsonObject {["title"]="Example book",["chapters"]=new JsonArray("guide.md","index.md"),["printHtml"]=true,["epub"]=true});
   Expect.True((await p.Build()).Success); string print=p.ReadOutput("_docforge/book/print.html");
   Expect.True(print.IndexOf("Installation",StringComparison.Ordinal)<print.IndexOf("Example manual",StringComparison.Ordinal)); Expect.True(!print.Contains("xref:",StringComparison.Ordinal));
   string epub=Path.Combine(p.Output,"_docforge/book/manual.epub"); string before=RenderCache.Hash(File.ReadAllBytes(epub)); using(var zip=ZipFile.OpenRead(epub)){Expect.Equal("mimetype",zip.Entries[0].FullName); foreach(var entry in zip.Entries.Where(e=>e.FullName.EndsWith(".xhtml") || e.FullName.EndsWith(".opf"))){using var stream=entry.Open();_ = XDocument.Load(stream);}}
   Expect.True((await p.Build()).Success); Expect.Equal(before,RenderCache.Hash(File.ReadAllBytes(epub)));
  });
  Suite.AddAsync("missing chapter never replaces an existing publication",["DOC-023","DOC-111"],async()=>{
   var p=new TestProject(); Expect.True((await p.Build()).Success);string before=p.OutputHashes();p.Configure(c=>c["book"]=new JsonObject {["title"]="Bad",["chapters"]=new JsonArray("missing.md")});Expect.True(!(await p.Build()).Success);Expect.Equal(before,p.OutputHashes());
  });
 }
}
