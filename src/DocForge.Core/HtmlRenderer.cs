using System.Net;
namespace DocForge;
public static class HtmlRenderer
{
 public static string Escape(string text) => WebUtility.HtmlEncode(text);
 public static string Render(DocPage page, ResolvedBuild build, NavigationContext? navigation = null)
 {
  string title = Escape(page.Title);
  return "<!doctype html>\n<html lang=\"" + Escape(build.Config.Locale) + "\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>" + title + "</title><link rel=\"stylesheet\" href=\"" + UrlPaths.Site(build.Config.BasePath, "_docforge/style.css") + "\"></head><body><a class=\"skip\" href=\"#main\">Skip to content</a><header><a href=\"" + UrlPaths.Site(build.Config.BasePath, UrlPaths.RouteFor(build.Config.Entry)) + "\">" + Escape(build.Config.Project) + "</a></header>" + SearchIndex.Form(build) + NavigationBuilder.Render(page, build, navigation) + "<main id=\"main\">" + MarkdownFrontend.Render(page) + NavigationBuilder.ReadingOrder(build, navigation) + "</main><footer>Built with DocForge</footer></body></html>\n";
 }
}
