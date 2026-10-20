using System.Net;
namespace DocForge;
public static class HtmlRenderer
{
 public static string Escape(string text) => WebUtility.HtmlEncode(text);
 public static string Render(DocPage page, ResolvedBuild build, NavigationContext? navigation = null, ThemePackage? theme = null)
 {
  string title = Escape(page.Title);
  string body = MarkdownFrontend.Render(page);
  var controls=HtmlIds.Allocate(body);
  if (theme is not null) return theme.Render(page, build, body, navigation);
  return "<!doctype html>\n<html lang=\"" + Escape(page.Scope?.Locale ?? build.Config.Locale) + "\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>" + title + "</title>" + PublicationMetadata.Head(page,build) + "<link rel=\"stylesheet\" href=\"" + UrlPaths.Site(build.Config.BasePath, "_docforge/style.css") + "\"></head><body><a class=\"skip\" href=\"#"+controls.Main+"\">Skip to content</a><header><a href=\"" + UrlPaths.Site(build.Config.BasePath, UrlPaths.RouteFor(build.Config.Entry)) + "\">" + Escape(build.Config.Project) + "</a></header>" + PublicationMetadata.Switcher(build) + SearchIndex.Form(build,controls) + NavigationBuilder.Render(page, build, navigation) + "<main id=\""+controls.Main+"\">" + body + NavigationBuilder.ReadingOrder(build, navigation) + "</main><footer>Built with DocForge</footer></body></html>\n";
 }
}
