namespace DocForge;
public static class GeneralIndex
{
 public static async Task WriteAsync(IReadOnlyList<DocPage> pages, ResolvedBuild build, string output, CancellationToken token)
 {
  var entries = pages.SelectMany(p => p.LocalSymbols.Where(s => s.Kind == "index").Select(s => new { s.Name, Url = UrlPaths.Site(build.Config.BasePath, p.Route, s.Anchor) })).OrderBy(s => s.Name, StringComparer.Ordinal).ThenBy(s => s.Url, StringComparer.Ordinal).ToArray();
  string body = "<!doctype html><html lang=\"" + HtmlRenderer.Escape(build.Config.Locale) + "\"><head><meta charset=\"utf-8\"><title>General index</title></head><body><main><h1>General index</h1><ul>" + string.Concat(entries.Select(e => "<li><a href=\"" + e.Url + "\">" + HtmlRenderer.Escape(e.Name) + "</a></li>")) + "</ul></main></body></html>\n";
  await File.WriteAllTextAsync(Path.Combine(output, "genindex.html"), body, token);
 }
}
