using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using System.Xml.Linq;
namespace DocForge;
public static class EpubHtml
{
 static readonly XNamespace X="http://www.w3.org/1999/xhtml";
 static readonly HashSet<string> Tags=new("a abbr aside b blockquote br caption code col colgroup dd div dl dt em figcaption figure h1 h2 h3 h4 h5 h6 hr i img li ol p pre section small span strong sub sup table tbody td th thead tr ul".Split(' '),StringComparer.Ordinal);
 static readonly HashSet<string> Attributes=new("id title class lang role alt colspan rowspan scope headers start aria-label aria-labelledby aria-describedby".Split(' '),StringComparer.Ordinal);
 public static IEnumerable<XNode> Convert(string html,Func<string,string> link,IReadOnlyDictionary<string,string> images)
 {
  var document=new HtmlParser().ParseDocument(html);
  return document.Body!.ChildNodes.SelectMany(Node).ToArray();
  IEnumerable<XNode> Node(INode node){
   if(node is IText text){yield return new XText(text.Data);yield break;}
   if(node is not IElement element)yield break;
   string name=element.LocalName;string target=name=="details"?"section":name=="summary"?"p":name;
   if(!Tags.Contains(target)){yield return new XElement(X+"pre",element.OuterHtml);yield break;}
   if(name=="img"){
    string source=element.GetAttribute("src")??"",alt=element.GetAttribute("alt")??"";
    if(images.TryGetValue(source,out var image)){var img=new XElement(X+"img",new XAttribute("src",image),new XAttribute("alt",alt));foreach(var attribute in element.Attributes)if(Attributes.Contains(attribute.LocalName))img.SetAttributeValue(attribute.LocalName,attribute.Value);yield return img;}
    else if(Uri.TryCreate(source,UriKind.Absolute,out var remote)&&remote.Scheme is "http" or "https")yield return new XElement(X+"a",new XAttribute("href",source),alt);
    else yield return new XText(alt);
    yield break;
   }
   var result=new XElement(X+target);
   foreach(var attribute in element.Attributes)if(Attributes.Contains(attribute.LocalName))result.SetAttributeValue(attribute.LocalName,attribute.Value);
   if(name=="a" && element.GetAttribute("href") is {} href){
    if(Uri.TryCreate(href,UriKind.Absolute,out var uri) && !href.StartsWith('/') && uri.Scheme is not ("http" or "https" or "mailto" or "tel"))throw new DocForgeException("DOC_EPUB_RESOURCE","Unsupported EPUB link scheme: "+uri.Scheme);
    result.SetAttributeValue("href",link(href));
   }
   XNamespace epub="http://www.idpf.org/2007/ops";
   if(name=="a" && (element.GetAttribute("href")??"").StartsWith("#fn:",StringComparison.Ordinal))result.SetAttributeValue(epub+"type","noteref");
   if(name=="li" && (element.Id??"").StartsWith("fn:",StringComparison.Ordinal))result.SetAttributeValue(epub+"type","footnote");
   result.Add(element.ChildNodes.SelectMany(Node));yield return result;
  }
 }
}
