using System.Net;
using System.Text.RegularExpressions;
namespace DocForge;
public static class PrintBook
{
 public static string Prefix(DocPage page)=>"chapter-"+RenderCache.HashText(page.Route)[..16];
 public static string Render(ResolvedBuild build,IReadOnlyList<DocPage> chapters)
 {
  var body=new System.Text.StringBuilder(); var links=chapters.ToDictionary(p=>UrlPaths.Site(build.Config.BasePath,p.Route),p=>Prefix(p),StringComparer.Ordinal);
  foreach(var page in chapters) {
   string prefix=Prefix(page),html=MarkdownFrontend.Render(page);
   html=Regex.Replace(html,"(?<![\\w:-])(?<attr>id|href|src)=\"(?<value>[^\"]*)\"",m=>{
    string attr=m.Groups["attr"].Value,value=WebUtility.HtmlDecode(m.Groups["value"].Value);
    if(attr=="id")value=prefix+"-"+value;
    if(attr=="href") {
     if(value.StartsWith('#'))value="#"+prefix+"-"+value[1..];
     else { string[] parts=value.Split('#',2); if(links.TryGetValue(parts[0],out string? chapter))value="#"+chapter+(parts.Length==2?"-"+Uri.UnescapeDataString(parts[1]):""); else if(value.StartsWith(build.Config.BasePath,StringComparison.Ordinal))value="../../"+value[build.Config.BasePath.Length..]; }
    }
    if(attr=="src" && value.StartsWith(build.Config.BasePath,StringComparison.Ordinal))value="../../"+value[build.Config.BasePath.Length..];
    return attr+"=\""+HtmlRenderer.Escape(value)+"\"";
   });
   body.Append("<article lang=\""+HtmlRenderer.Escape(page.Scope?.Locale??build.Config.Locale)+"\" id=\""+prefix+"\">"+html+"</article>");
  }
  return "<!doctype html><html lang=\""+HtmlRenderer.Escape(build.Config.Locale)+"\"><head><meta charset=\"utf-8\"><title>"+HtmlRenderer.Escape(build.Config.Book!.Title)+"</title><link rel=\"stylesheet\" href=\"../style.css\"><style>@media print{article{break-before:page}pre{white-space:pre-wrap}a{color:inherit}details>*{display:block}summary{font-weight:bold}}</style></head><body><main>"+body+"</main></body></html>";
 }
}
