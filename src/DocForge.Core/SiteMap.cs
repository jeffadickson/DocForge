using System.Xml.Linq;
namespace DocForge;
public static class SiteMap
{
 public static async Task WriteAsync(ResolvedBuild build,IReadOnlyList<DocPage> pages,string output,CancellationToken token)
 {
  if(build.Config.Publishing is not { } publishing)return;
  XNamespace ns="http://www.sitemaps.org/schemas/sitemap/0.9";
  var root=new XElement(ns+"urlset",pages.OrderBy(p=>p.Route,StringComparer.Ordinal).Select(p=>new XElement(ns+"url",new XElement(ns+"loc",new Uri(new Uri(publishing.SiteUrl),UrlPaths.EncodeRoute(p.Route)).AbsoluteUri))));
  await File.WriteAllTextAsync(Path.Combine(output,"sitemap.xml"),new XDocument(root).ToString(),token);
 }
}
