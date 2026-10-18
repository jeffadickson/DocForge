namespace DocForge;
public static class SemanticResolver
{
 public static void Resolve(DocPage page, SymbolIndex index, BuildConfig config, DiagnosticBag diagnostics)
 {
  foreach (var link in page.Links.Where(l => l.OriginalUrl.StartsWith("xref:", StringComparison.Ordinal)))
  {
   string[] parts = Uri.UnescapeDataString(link.OriginalUrl[5..]).Split(':', 3);
   if (parts.Length != 3 || parts.Any(string.IsNullOrWhiteSpace)) { diagnostics.Add(new("DOC_REF_SYNTAX", "Use xref:domain:kind:canonical-name.", Source: link.Source)); continue; }
   var target = index.Resolve(parts[0], parts[1], parts[2], link.Source);
   if (target is null) continue;
   link.Node.Url = UrlPaths.Site(config.BasePath, target.Page.Route, target.Anchor);
   page.Dependencies.Add(target.Page.FullPath);
  }
 }
}
