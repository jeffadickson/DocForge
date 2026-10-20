using System.IO.Compression;
using System.Xml.Linq;
using System.Text;
using Markdig.Renderers.Html;
using Markdig.Syntax.Inlines;
namespace DocForge;
public static class EpubBook
{
 private static readonly XNamespace Epub="http://www.idpf.org/2007/ops";
 private static readonly XNamespace Xhtml="http://www.w3.org/1999/xhtml";
 public static async Task WriteAsync(ResolvedBuild build,IReadOnlyList<DocPage> chapters,string output,CancellationToken token)
 {
  token.ThrowIfCancellationRequested();
  using var buffer=new MemoryStream();
  using(var zip=new ZipArchive(buffer,ZipArchiveMode.Create,true)) {
   void Entry(string path,string text,CompressionLevel level=CompressionLevel.Optimal) {
    var entry=zip.CreateEntry(path,level); entry.LastWriteTime=new DateTimeOffset(2000,1,1,0,0,0,TimeSpan.Zero); using var writer=new StreamWriter(entry.Open(),new UTF8Encoding(false)); writer.Write(text);
   }
   Entry("mimetype","application/epub+zip",CompressionLevel.NoCompression);
   Entry("META-INF/container.xml","<?xml version=\"1.0\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"OEBPS/package.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>");
   XNamespace opf="http://www.idpf.org/2007/opf",dc="http://purl.org/dc/elements/1.1/";
   string identity=RenderCache.HashText(System.Text.Json.JsonSerializer.Serialize(new{build.Config.Project,build.Config.Version,build.Config.Locale,build.Config.Book!.Title,Chapters=chapters.Select(p=>new{p.Route,p.Title,p.Text,Scope=p.Scope is null?null:new{p.Scope.Project,p.Scope.Version,p.Scope.Locale,p.Scope.Prefix}})},ConfigurationJson.Options));
   var manifest=new XElement(opf+"manifest",new XElement(opf+"item",new XAttribute("id","nav"),new XAttribute("href","nav.xhtml"),new XAttribute("media-type","application/xhtml+xml"),new XAttribute("properties","nav")));
   var spine=new XElement(opf+"spine");
   var pageUrls=chapters.Select((p,i)=>(url:UrlPaths.Site(build.Config.BasePath,p.Route),file:"c"+i+".xhtml")).ToDictionary(x=>x.url,x=>x.file,StringComparer.Ordinal);
   var images=new Dictionary<string,string>(StringComparer.Ordinal);var mediaRoutes=new Dictionary<string,string>(StringComparer.Ordinal);
   foreach(var link in chapters.SelectMany(p=>p.Links).Where(l=>l.Node.IsImage)) {
    token.ThrowIfCancellationRequested();
    string url=link.Node.Url??"";
    if(!url.StartsWith(build.Config.BasePath,StringComparison.Ordinal) || url.StartsWith("//",StringComparison.Ordinal))continue;
    string route=Uri.UnescapeDataString(url[build.Config.BasePath.Length..].Split('#','?')[0]); string local=PathRules.Confined(Path.GetDirectoryName(Path.GetDirectoryName(output)!)!,route);
    if(!File.Exists(local))continue;
    string media=StaticPaths.ContentType(local).Split(';')[0]; if(!media.StartsWith("image/",StringComparison.Ordinal))continue;
    if(images.ContainsKey(url))continue;
    if(mediaRoutes.TryGetValue(route,out string? existing)){images[url]=existing;continue;}
    string name="images/"+RenderCache.HashText(route)[..24]+Path.GetExtension(local); images[url]=name;mediaRoutes[route]=name;
    var asset=zip.CreateEntry("OEBPS/"+name); asset.LastWriteTime=new DateTimeOffset(2000,1,1,0,0,0,TimeSpan.Zero); using(var target=asset.Open())using(var source=File.OpenRead(local))source.CopyTo(target);
    manifest.Add(new XElement(opf+"item",new XAttribute("id","image"+images.Count),new XAttribute("href",name),new XAttribute("media-type",media)));
   }
   for(int i=0;i<chapters.Count;i++) {
    token.ThrowIfCancellationRequested();
    string id="c"+i; manifest.Add(new XElement(opf+"item",new XAttribute("id",id),new XAttribute("href",id+".xhtml"),new XAttribute("media-type","application/xhtml+xml"))); spine.Add(new XElement(opf+"itemref",new XAttribute("idref",id)));
    Entry("OEBPS/"+id+".xhtml",Chapter(build,chapters[i],pageUrls,images));
   }
   var package=new XElement(opf+"package",new XAttribute("version","3.0"),new XAttribute("unique-identifier","book-id"),
    new XElement(opf+"metadata",new XElement(dc+"identifier",new XAttribute("id","book-id"),"urn:sha256:"+identity),new XElement(dc+"title",build.Config.Book!.Title),new XElement(dc+"language",build.Config.Locale),new XElement(opf+"meta",new XAttribute("property","dcterms:modified"),"2000-01-01T00:00:00Z")),manifest,spine);
   Entry("OEBPS/package.opf",new XDocument(package).ToString());
   XNamespace epub="http://www.idpf.org/2007/ops";
   Entry("OEBPS/nav.xhtml",new XDocument(new XElement(Xhtml+"html",new XAttribute("lang",build.Config.Locale),new XAttribute(XNamespace.Xml+"lang",build.Config.Locale),new XElement(Xhtml+"head",new XElement(Xhtml+"title","Contents")),new XElement(Xhtml+"body",new XElement(Xhtml+"nav",new XAttribute(epub+"type","toc"),new XElement(Xhtml+"ol",chapters.Select((p,i)=>new XElement(Xhtml+"li",new XElement(Xhtml+"a",new XAttribute("href","c"+i+".xhtml"),p.Title)))))))).ToString());
  }
  await File.WriteAllBytesAsync(Path.Combine(output,"manual.epub"),buffer.ToArray(),token);
 }
 private static IEnumerable<XNode> Nodes(ContainerInline? container,Func<string,string> link,IReadOnlyDictionary<string,string> images)
 {
  if(container is null)yield break;
  for(var node=container.FirstChild;node is not null;node=node.NextSibling){
   switch(node){
    case Markdig.Extensions.Footnotes.FootnoteLink footnote:
     if(!footnote.IsBackLink)yield return new XElement(Xhtml+"sup",new XElement(Xhtml+"a",new XAttribute("href","#footnote-"+footnote.Footnote.Order),new XAttribute(Epub+"type","noteref"),footnote.Footnote.Order));break;
    case LiteralInline text:yield return new XText(text.Content.ToString());break;
    case HtmlEntityInline entity:yield return new XText(entity.Transcoded.ToString());break;
    case AutolinkInline auto:yield return new XElement(Xhtml+"a",new XAttribute("href",auto.IsEmail?"mailto:"+auto.Url:auto.Url),auto.Url);break;
    case CodeInline code:yield return new XElement(Xhtml+"code",code.Content);break;
    case LineBreakInline lineBreak:yield return lineBreak.IsHard?(XNode)new XElement(Xhtml+"br"):new XText(" ");break;
    case LinkInline image when image.IsImage:
     if(images.TryGetValue(image.Url??"",out var imagePath))yield return new XElement(Xhtml+"img",new XAttribute("src",imagePath),new XAttribute("alt",MarkdownFrontend.Plain(image)),image.Title is {Length:>0}?new XAttribute("title",image.Title):null);
     else if(Uri.TryCreate(image.Url,UriKind.Absolute,out var remote) && remote.Scheme is "http" or "https")yield return new XElement(Xhtml+"a",new XAttribute("href",image.Url!),MarkdownFrontend.Plain(image));
     else yield return new XText(MarkdownFrontend.Plain(image));
     break;
    case LinkInline anchor:yield return new XElement(Xhtml+"a",new XAttribute("href",link(anchor.Url??"")),anchor.Title is {Length:>0}?new XAttribute("title",anchor.Title):null,Nodes(anchor,link,images));break;
    case EmphasisInline emphasis:yield return new XElement(Xhtml+(emphasis.DelimiterCount>=2?"strong":"em"),Nodes(emphasis,link,images));break;
    case HtmlInline raw:yield return new XText(raw.Tag);break;
    case ContainerInline nested:foreach(var child in Nodes(nested,link,images))yield return child;break;
   }
  }
 }
 private static string Chapter(ResolvedBuild build,DocPage page,IReadOnlyDictionary<string,string> pageUrls,IReadOnlyDictionary<string,string> images)
 {
  var body=new XElement(Xhtml+"body");
  IEnumerable<XNode> Blocks(Markdig.Syntax.ContainerBlock container){
   foreach(var block in container){
    if(block is Markdig.Syntax.CodeBlock code)yield return new XElement(Xhtml+"pre",new XElement(Xhtml+"code",code is Markdig.Syntax.FencedCodeBlock fenced && !string.IsNullOrWhiteSpace(fenced.Info)?new XAttribute("class","language-"+fenced.Info.Split(' ')[0]):null,code.Lines.ToString()));
    else if(block is Markdig.Syntax.HeadingBlock heading){var element=new XElement(Xhtml+("h"+heading.Level),Nodes(heading.Inline,Link,images));if(heading.GetAttributes().Id is string id)element.SetAttributeValue("id",id);yield return element;}
    else if(block is Markdig.Syntax.HtmlBlock html)yield return new XElement(Xhtml+"pre",html.Lines.ToString());
    else if(block is Markdig.Syntax.ListBlock list)yield return new XElement(Xhtml+(list.IsOrdered?"ol":"ul"),list.IsOrdered?new XAttribute("start",list.OrderedStart??"1"):null,Blocks(list));
    else if(block is Markdig.Syntax.ListItemBlock item)yield return new XElement(Xhtml+"li",Blocks(item));
    else if(block is Markdig.Syntax.QuoteBlock quote)yield return new XElement(Xhtml+"blockquote",Blocks(quote));
    else if(block is Markdig.Syntax.ThematicBreakBlock)yield return new XElement(Xhtml+"hr");
    else if(block is Markdig.Extensions.Tables.Table table)yield return new XElement(Xhtml+"table",Blocks(table));
    else if(block is Markdig.Extensions.Tables.TableRow row)yield return new XElement(Xhtml+"tr",row.SelectMany(cell=>cell is Markdig.Extensions.Tables.TableCell tableCell?new[]{new XElement(Xhtml+(row.IsHeader?"th":"td"),Blocks(tableCell))}:Array.Empty<XElement>()));
    else if(block is Markdig.Extensions.Footnotes.FootnoteGroup group)yield return new XElement(Xhtml+"section",new XAttribute("aria-label","Footnotes"),Blocks(group));
    else if(block is Markdig.Extensions.Footnotes.Footnote note)yield return new XElement(Xhtml+"aside",new XAttribute("id","footnote-"+note.Order),new XAttribute(Epub+"type","footnote"),Blocks(note));
    else if(block is Markdig.Syntax.ContainerBlock nested){foreach(var child in Blocks(nested))yield return child;}
    else if(block is Markdig.Syntax.LeafBlock leaf && leaf.Inline is not null)yield return new XElement(Xhtml+"p",Nodes(leaf.Inline,Link,images));
   }
  }
  if(page.RelativePath.EndsWith(".rst",StringComparison.OrdinalIgnoreCase))body.Add(EpubHtml.Convert(MarkdownFrontend.Render(page),Link,images));
  else body.Add(Blocks(page.Ast));
  string Link(string value) { if(images.TryGetValue(value,out var image))return image;int split=value.IndexOfAny(['?','#']);string path=split<0?value:value[..split];return pageUrls.TryGetValue(path,out var file)?file+(split<0?"":value[split..]):value; }
  var ids=body.Descendants().Attributes("id").Select(a=>a.Value).ToHashSet(StringComparer.Ordinal);
  foreach(var symbol in page.LocalSymbols.Where(s=>s.Anchor.Length>0))if(ids.Add(symbol.Anchor))body.Add(new XElement(Xhtml+"span",new XAttribute("id",symbol.Anchor)));
  if(page.Links.Count>0)body.Add(new XElement(Xhtml+"section",new XElement(Xhtml+"h2","References"),new XElement(Xhtml+"ul",page.Links.Select(l=>new XElement(Xhtml+"li",new XElement(Xhtml+"a",new XAttribute("href",Link(l.Node.Url??"")),MarkdownFrontend.Plain(l.Node)))))));

  return new XDocument(new XElement(Xhtml+"html",new XAttribute("lang",page.Scope?.Locale??build.Config.Locale),new XAttribute(XNamespace.Xml+"lang",page.Scope?.Locale??build.Config.Locale),new XElement(Xhtml+"head",new XElement(Xhtml+"title",page.Title),new XElement(Xhtml+"style","body{font-family:serif;line-height:1.5}pre{white-space:pre-wrap}img{max-width:100%;height:auto}table{border-collapse:collapse}th,td{border:1px solid;padding:.3em}blockquote{border-left:2px solid;padding-left:1em}")),body)).ToString();
 }
}
