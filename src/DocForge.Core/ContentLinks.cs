namespace DocForge;
public sealed record AssetEntry(string FullPath, string Route);
public static class ContentLinks
{
 public static void Resolve(DocPage page, PageTargets targets, ResolvedBuild build, Dictionary<string, AssetEntry> assets, DiagnosticBag diagnostics)
 {
  foreach (var link in page.Links.Where(l => !l.OriginalUrl.StartsWith("xref:", StringComparison.Ordinal)))
  {
   string url = link.OriginalUrl;
   if (url.Length == 0) continue;
   if (url.StartsWith("//", StringComparison.Ordinal)) continue;
   if (Uri.TryCreate(url, UriKind.Absolute, out var external) && external.Scheme is "https" or "http" or "mailto" or "tel") continue;
   if (Uri.TryCreate(url, UriKind.Absolute, out external) && !url.StartsWith('/')) { diagnostics.Add(new("DOC_LINK_SCHEME", $"Unsupported link scheme: {external.Scheme}", Source: link.Source)); continue; }
   string[] split = url.Split('#', 2); string fragment = split.Length == 2 ? Uri.UnescapeDataString(split[1]) : "";
   string[] query = split[0].Split('?', 2); string path = Uri.UnescapeDataString(query[0]); string suffix = query.Length == 2 ? "?" + query[1] : "";
   if (path.Length == 0) { PageTargets.FragmentExists(page, fragment, link.Source, diagnostics); continue; }
   try
   {
    string root = page.Scope?.Root ?? build.SourceRoot;
    string full = path.StartsWith('/') ? PathRules.Confined(root, path.TrimStart('/')) : PathRules.Confined(root, Path.GetRelativePath(root, Path.GetFullPath(path, Path.GetDirectoryName(link.OriginFullPath ?? page.FullPath)!)));
    string relative = PathRules.Portable(Path.GetRelativePath(root, full));
    relative = page.Scope is { } scope ? scope.Prefix + "/" + relative : relative;
    var target = targets.Find(relative);
    if (target is not null)
    {
     if(link.Node.IsImage){diagnostics.Add(new("DOC_IMAGE_DOCUMENT","An image cannot target a documentation page.",Source:link.Source));continue;}
     if (!PageTargets.FragmentExists(target, fragment, link.Source, diagnostics)) continue;
     link.Node.Url = UrlPaths.Site(build.Config.BasePath, target.Route) + suffix + (fragment.Length > 0 ? "#" + Uri.EscapeDataString(fragment) : "");
     page.Dependencies.UnionWith(target.Dependencies);
    }
    else if (File.Exists(full))
    {
     string route = relative;
     assets.TryAdd(full, new(full, route)); page.Dependencies.Add(full);
     link.Node.Url = UrlPaths.Site(build.Config.BasePath, route) + suffix + (fragment.Length > 0 ? "#" + Uri.EscapeDataString(fragment) : "");
    }
    else diagnostics.Add(new("DOC_REF_MISSING", $"Missing linked file: {relative}", Source: link.Source));
   }
   catch (DocForgeException error) { diagnostics.Add(error.Diagnostic with { Source = link.Source }); }
  }
 }
}
