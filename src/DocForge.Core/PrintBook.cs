using AngleSharp.Html.Parser;
namespace DocForge;
public static class PrintBook
{
 public static string Prefix(DocPage page)=>"chapter-"+RenderCache.HashText(page.Route)[..16];
 public static string Render(ResolvedBuild build,IReadOnlyList<DocPage> chapters)
 {
  var body=new System.Text.StringBuilder();var links=chapters.ToDictionary(p=>UrlPaths.Site(build.Config.BasePath,p.Route),p=>Prefix(p),StringComparer.Ordinal);
  foreach(var page in chapters){
   string prefix=Prefix(page);var document=new HtmlParser().ParseDocument(MarkdownFrontend.Render(page));
   var map=document.Body!.QuerySelectorAll("[id]").ToDictionary(e=>e.Id!,e=>prefix+"-"+e.Id,StringComparer.Ordinal);
   foreach(var element in document.Body.QuerySelectorAll("[id]"))element.Id=map[element.Id!];
   HtmlIds.RewriteReferences(document.Body.QuerySelectorAll("*"),map);
   foreach(var element in document.Body.QuerySelectorAll("[href],[src]"))foreach(string attr in new[]{"href","src"}){
    if(element.GetAttribute(attr) is not {} value || value.StartsWith('#') || value.StartsWith("//",StringComparison.Ordinal))continue;
    if(attr=="href"){string[] parts=value.Split('#',2);string path=parts[0].Split('?',2)[0];if(links.TryGetValue(path,out string? chapter)){element.SetAttribute(attr,"#"+chapter+(parts.Length==2?"-"+Uri.UnescapeDataString(parts[1]):""));continue;}}
    if(value.StartsWith(build.Config.BasePath,StringComparison.Ordinal))element.SetAttribute(attr,"../../"+value[build.Config.BasePath.Length..]);
   }
   body.Append("<article lang=\""+HtmlRenderer.Escape(page.Scope?.Locale??build.Config.Locale)+"\" id=\""+prefix+"\">"+document.Body.InnerHtml+"</article>");
  }
  return "<!doctype html><html lang=\""+HtmlRenderer.Escape(build.Config.Locale)+"\"><head><meta charset=\"utf-8\"><title>"+HtmlRenderer.Escape(build.Config.Book!.Title)+"</title><link rel=\"stylesheet\" href=\"../style.css\"><style>@media print{article{break-before:page}pre{white-space:pre-wrap}a{color:inherit}details>*{display:block}summary{font-weight:bold}}</style></head><body><main>"+body+"</main></body></html>";
 }
}
