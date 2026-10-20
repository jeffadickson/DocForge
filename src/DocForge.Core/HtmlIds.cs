using AngleSharp.Dom;
using AngleSharp.Html.Parser;
namespace DocForge;
public sealed record ControlIds(string Main,string Form,string Input,string Results);
public static class HtmlIds
{
 public static void Validate(DocPage page,DiagnosticBag diagnostics)
 {
  var document=new HtmlParser().ParseDocument(MarkdownFrontend.Render(page));
  foreach(var duplicate in document.All.Where(e=>e.HasAttribute("id")).GroupBy(e=>e.Id,StringComparer.Ordinal).Where(g=>g.Count()>1))
   diagnostics.Add(new("DOC_HTML_ID_DUPLICATE","Rendered content contains duplicate ID: "+duplicate.Key+". Give authored anchors and glossary terms distinct IDs.",Source:new(page.RelativePath,1,1)));
 }
 public static ControlIds Allocate(params string[] markup)
 {
  var used=markup.SelectMany(s=>new HtmlParser().ParseDocument(s).All.Where(e=>e.HasAttribute("id")).Select(e=>e.Id??"")).ToHashSet(StringComparer.Ordinal);
  return new(Unique("main",used),Unique("docforge-search",used),Unique("search-query",used),Unique("search-results",used));
 }
 public static string Unique(string preferred,HashSet<string> used){string id=preferred;for(int n=2;!used.Add(id);n++)id=preferred+"-"+n;return id;}
 public static string AvoidContentCollisions(string template,string content)
 {
  string[] markupTokens=["content","search","navigation","readingOrder","publicationHead","variants"];
  foreach(string token in markupTokens)template=template.Replace("{{"+token+"}}","<!--docforge-token-"+token+"-->",StringComparison.Ordinal);
  var document=new HtmlParser().ParseDocument(template);var authored=new HtmlParser().ParseDocument(content).All.Where(e=>e.HasAttribute("id")).Select(e=>e.Id??"").ToHashSet(StringComparer.Ordinal);
  var shell=document.All.Where(e=>e.HasAttribute("id")).ToArray();var duplicates=shell.GroupBy(e=>e.Id,StringComparer.Ordinal).FirstOrDefault(g=>g.Count()>1);
  if(duplicates is not null)throw new DocForgeException("DOC_THEME_ID_DUPLICATE","Theme contains duplicate IDs: "+duplicates.Key);
  var used=authored.Concat(shell.Select(e=>e.Id??"")).ToHashSet(StringComparer.Ordinal);var map=new Dictionary<string,string>(StringComparer.Ordinal);
  foreach(var element in shell)if(element.Id is {Length:>0} id && authored.Contains(id)){string replacement=Unique(id,used);map[id]=replacement;element.Id=replacement;}
  RewriteReferences(document.All,map);
  string result="<!doctype html>"+document.DocumentElement.OuterHtml;
  foreach(string token in markupTokens)result=result.Replace("<!--docforge-token-"+token+"-->","{{"+token+"}}",StringComparison.Ordinal);
  return result;
 }
 public static void RewriteReferences(IEnumerable<IElement> elements,IReadOnlyDictionary<string,string> map)
 {
  foreach(var element in elements){
   foreach(string attribute in new[]{"for","headers","aria-labelledby","aria-describedby","aria-controls","aria-owns","aria-flowto","aria-activedescendant","aria-details","aria-errormessage","list","form"})
    if(element.GetAttribute(attribute) is { } value)element.SetAttribute(attribute,string.Join(' ',value.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries).Select(id=>map.GetValueOrDefault(id,id))));
   foreach(string attribute in new[]{"href","xlink:href"})if(element.GetAttribute(attribute) is { } value && value.StartsWith('#')&&map.TryGetValue(Uri.UnescapeDataString(value[1..]),out var target))element.SetAttribute(attribute,"#"+Uri.EscapeDataString(target));
  }
 }
}
