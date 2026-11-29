using System.Net;
namespace DocForge;
public static class HtmlRenderer
{
 public static string Escape(string text) => WebUtility.HtmlEncode(text);
 public static string Render(DocPage page, ResolvedBuild build, NavigationContext? navigation = null, ThemePackage? theme = null)
 {
  string title = Escape(page.Title);
  string body = SyntaxHighlighter.EnhanceHtml(MarkdownFrontend.Render(page));
  var controls = HtmlIds.Allocate(body);
  if (theme is not null) return theme.Render(page, build, body, navigation);
  string toc = RenderOnThisPage(page);
  string nav = NavigationBuilder.Render(page, build, navigation);
  string shellClass = string.IsNullOrEmpty(toc) ? "df-shell df-no-toc" : "df-shell";
  string versionPill = build.Config.Version is { Length: > 0 } v && v != "current" ? $" <span class=\"df-version\">{Escape(v)}</span>" : "";
  var agentOpts = build.Config.AgentDocs ?? new AgentDocsOptions();
  string mdAlternate = agentOpts.Enabled && agentOpts.MarkdownMirrors && !page.ExcludeFromSearch
   ? $"<link rel=\"alternate\" type=\"text/markdown\" href=\"{UrlPaths.Site(build.Config.BasePath, AgentOutputs.MarkdownMirrorRelativePath(page.Route))}\">"
   : "";
  return "<!doctype html>\n<html lang=\"" + Escape(page.Scope?.Locale ?? build.Config.Locale) + "\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>" + title + "</title>" + PublicationMetadata.Head(page,build) + mdAlternate + "<link rel=\"stylesheet\" href=\"" + UrlPaths.Site(build.Config.BasePath, "_docforge/style.css") + "\"></head><body><a class=\"skip\" href=\"#"+controls.Main+"\">Skip to content</a><header class=\"df-header\"><div class=\"df-brand\"><a href=\"" + UrlPaths.Site(build.Config.BasePath, UrlPaths.RouteFor(build.Config.Entry)) + "\">" + Escape(build.Config.Project) + "</a>" + versionPill + "</div><div class=\"df-header-tools\">" + PublicationMetadata.Switcher(build) + SearchIndex.Form(build,controls) + "<button type=\"button\" class=\"df-theme-toggle\" aria-label=\"Toggle theme\" title=\"Toggle light/dark theme\">Theme</button></div></header><div class=\"" + shellClass + "\"><aside class=\"df-sidebar\">" + nav + "</aside><main id=\""+controls.Main+"\" class=\"df-main\">" + body + NavigationBuilder.ReadingOrder(build, navigation) + "</main>" + toc + "</div><footer class=\"df-footer\">Built with DocForge · <a href=\"" + UrlPaths.Site(build.Config.BasePath, "_docforge/llms.txt") + "\">llms.txt</a></footer></body></html>\n";
 }

 private static string RenderOnThisPage(DocPage page)
 {
  var items = page.Headings.Where(h => h.Level is >= 2 and <= 3).ToArray();
  if (items.Length == 0) return "";
  var sb = new System.Text.StringBuilder("<aside class=\"df-toc\" aria-label=\"On this page\"><div class=\"df-toc-title\">On this page</div><ul>");
  foreach (var h in items)
   sb.Append($"<li class=\"df-toc-l{h.Level}\"><a href=\"#{Uri.EscapeDataString(h.Id)}\">{Escape(h.Title)}</a></li>");
  sb.Append("</ul></aside>");
  return sb.ToString();
 }
}
