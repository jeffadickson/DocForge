namespace DocForge;
public sealed record NavigationItem(DocPage Page, string Title);
public sealed record NavigationContext(IReadOnlyList<NavigationItem> Items, NavigationItem? Previous, NavigationItem? Next);
public static class NavigationBuilder
{
 public static IReadOnlyList<NavigationItem> Create(ResolvedBuild build, PageTargets targets, DiagnosticBag diagnostics)
 {
  var result = new List<NavigationItem>(); var visited = new HashSet<string>(StringComparer.Ordinal);
  foreach (var entry in build.Config.Navigation ?? [])
  {
   if (entry is null || string.IsNullOrWhiteSpace(entry.Page)) { diagnostics.Add(new("DOC_NAV_ENTRY", "Navigation entries require a page.", Source: new(Path.GetFileName(build.Document.FilePath), 1, 1))); continue; }
   var page = targets.Find(entry.Page);
   if (page is null) { diagnostics.Add(new("DOC_NAV_MISSING", $"Navigation page not found: {entry.Page}", Source: new(Path.GetFileName(build.Document.FilePath), 1, 1))); continue; }
   if (!visited.Add(page.RelativePath)) { diagnostics.Add(new("DOC_NAV_DUPLICATE", $"Duplicate navigation page: {entry.Page}")); continue; }
   result.Add(new(page, entry.Title ?? page.Title));
  }
  return result;
 }
 public static NavigationContext ForPage(DocPage page, IReadOnlyList<NavigationItem> items)
 {
  int index = -1; for (int i = 0; i < items.Count; i++) if (items[i].Page == page) { index = i; break; }
  return new(items, index > 0 ? items[index - 1] : null, index >= 0 && index + 1 < items.Count ? items[index + 1] : null);
 }
 public static string Render(DocPage page, ResolvedBuild build, NavigationContext? context)
 {
  if (context is null) return "";
  string Link(NavigationItem item) {
   string current = item.Page == page ? """ aria-current="page" """ : "";
   return $"""<a href="{UrlPaths.Site(build.Config.BasePath, item.Page.Route)}"{current}>{HtmlRenderer.Escape(item.Title)}</a>""";
  }
  string Outline(NavigationItem item) => build.Config.NavigationDepth <= 1 ? "" : "<ul>" + string.Concat(item.Page.Headings.Skip(1).Where(h => h.Level <= build.Config.NavigationDepth).Select(h => $"""<li><a href="{UrlPaths.Site(build.Config.BasePath, item.Page.Route, h.Id)}">{HtmlRenderer.Escape(h.Title)}</a></li>""")) + "</ul>";
  return """<nav aria-label="Documentation"><ul>""" + string.Concat(context.Items.Select(i => "<li>" + Link(i) + Outline(i) + "</li>")) + "</ul></nav>";
 }
 public static string ReadingOrder(ResolvedBuild build, NavigationContext? context)
 {
  if (context is null) return "";
  string Link(NavigationItem? item, string label) => item is null ? "<span></span>" : $"""<a rel="{label}" href="{UrlPaths.Site(build.Config.BasePath, item.Page.Route)}">{(label == "prev" ? "Previous: " : "Next: ")}{HtmlRenderer.Escape(item.Title)}</a>""";
  return """<nav class="reading-order" aria-label="Reading order">""" + Link(context.Previous, "prev") + Link(context.Next, "next") + "</nav>";
 }
}
