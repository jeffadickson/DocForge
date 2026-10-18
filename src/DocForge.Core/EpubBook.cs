using System.IO.Compression;
using System.Xml.Linq;
using System.Text;
namespace DocForge;
public static class EpubBook
{
 private static readonly XNamespace Xhtml="http://www.w3.org/1999/xhtml";
 public static async Task WriteAsync(ResolvedBuild build,IReadOnlyList<DocPage> chapters,string output,CancellationToken token)
 {
  using var buffer=new MemoryStream();
  using(var zip=new ZipArchive(buffer,ZipArchiveMode.Create,true)) {
   void Entry(string path,string text,CompressionLevel level=CompressionLevel.Optimal) {
    var entry=zip.CreateEntry(path,level); entry.LastWriteTime=new DateTimeOffset(2000,1,1,0,0,0,TimeSpan.Zero); using var writer=new StreamWriter(entry.Open(),new UTF8Encoding(false)); writer.Write(text);
   }
   Entry("mimetype","application/epub+zip",CompressionLevel.NoCompression);
   Entry("META-INF/container.xml","<?xml version=\"1.0\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"OEBPS/package.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>");
   XNamespace opf="http://www.idpf.org/2007/opf",dc="http://purl.org/dc/elements/1.1/";
   string identity=RenderCache.HashText(build.Config.Project+":"+build.Config.Version+":"+build.Config.Locale+":"+string.Join("\n",chapters.Select(p=>p.Text)));
   var manifest=new XElement(opf+"manifest",new XElement(opf+"item",new XAttribute("id","nav"),new XAttribute("href","nav.xhtml"),new XAttribute("media-type","application/xhtml+xml"),new XAttribute("properties","nav")));
   var spine=new XElement(opf+"spine");
   for(int i=0;i<chapters.Count;i++) {
    string id="c"+i; manifest.Add(new XElement(opf+"item",new XAttribute("id",id),new XAttribute("href",id+".xhtml"),new XAttribute("media-type","application/xhtml+xml"))); spine.Add(new XElement(opf+"itemref",new XAttribute("idref",id)));
    Entry("OEBPS/"+id+".xhtml",Chapter(build,chapters[i]));
   }
   var package=new XElement(opf+"package",new XAttribute("version","3.0"),new XAttribute("unique-identifier","book-id"),
    new XElement(opf+"metadata",new XElement(dc+"identifier",new XAttribute("id","book-id"),"urn:sha256:"+identity),new XElement(dc+"title",build.Config.Book!.Title),new XElement(dc+"language",build.Config.Locale),new XElement(opf+"meta",new XAttribute("property","dcterms:modified"),"2000-01-01T00:00:00Z")),manifest,spine);
   Entry("OEBPS/package.opf",new XDocument(package).ToString());
   XNamespace epub="http://www.idpf.org/2007/ops";
   Entry("OEBPS/nav.xhtml",new XDocument(new XElement(Xhtml+"html",new XAttribute(XNamespace.Xml+"lang",build.Config.Locale),new XElement(Xhtml+"head",new XElement(Xhtml+"title","Contents")),new XElement(Xhtml+"body",new XElement(Xhtml+"nav",new XAttribute(epub+"type","toc"),new XElement(Xhtml+"ol",chapters.Select((p,i)=>new XElement(Xhtml+"li",new XElement(Xhtml+"a",new XAttribute("href","c"+i+".xhtml"),p.Title)))))))).ToString());
  }
  await File.WriteAllBytesAsync(Path.Combine(output,"manual.epub"),buffer.ToArray(),token);
 }
 private static string Chapter(ResolvedBuild build,DocPage page)
 {
  var body=new XElement(Xhtml+"body");
  foreach(var block in MarkdownFrontend.Blocks(page.Ast).OfType<Markdig.Syntax.LeafBlock>()) {
   if(block is Markdig.Syntax.CodeBlock code)body.Add(new XElement(Xhtml+"pre",new XElement(Xhtml+"code",code.Lines.ToString())));
   else if(block is Markdig.Syntax.HeadingBlock heading) {
    string? id=page.Headings.FirstOrDefault(h=>h.Source.Line==heading.Line+1)?.Id;
    var element=new XElement(Xhtml+("h"+heading.Level),MarkdownFrontend.Plain(heading.Inline)); if(id is not null)element.SetAttributeValue("id",id); body.Add(element);
   }
   else if(block is Markdig.Syntax.HtmlBlock html)body.Add(new XElement(Xhtml+"pre",html.Lines.ToString()));
   else if(block.Inline is not null)body.Add(new XElement(Xhtml+"p",MarkdownFrontend.Plain(block.Inline)));
  }
  if(page.Links.Count>0)body.Add(new XElement(Xhtml+"section",new XElement(Xhtml+"h2","References"),new XElement(Xhtml+"ul",page.Links.Select(l=>new XElement(Xhtml+"li",new XElement(Xhtml+"a",new XAttribute("href",l.Node.Url??""),MarkdownFrontend.Plain(l.Node)))))));

  return new XDocument(new XElement(Xhtml+"html",new XAttribute(XNamespace.Xml+"lang",build.Config.Locale),new XElement(Xhtml+"head",new XElement(Xhtml+"title",page.Title)),body)).ToString();
 }
}
