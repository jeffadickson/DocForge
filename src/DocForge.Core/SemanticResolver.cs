namespace DocForge;
public static class SemanticResolver
{
 public static void Resolve(DocPage page, SymbolIndex index, BuildConfig config, DiagnosticBag diagnostics, ExternalSymbols? external = null)
 {
  foreach (var link in page.Links.Where(l => l.OriginalUrl.StartsWith("xref:", StringComparison.Ordinal)))
  {
   string[] parts = Uri.UnescapeDataString(link.OriginalUrl[5..]).Split(':', 3);
   if (parts.Length != 3 || parts.Any(string.IsNullOrWhiteSpace)) { diagnostics.Add(new("DOC_REF_SYNTAX", "Use xref:domain:kind:canonical-name.", Source: link.Source)); continue; }
   bool automaticTitle = parts[1] is "doc-title" or "figure-title" or "label-title";
   string kind = parts[1] == "doc-title" ? "doc" : parts[1] == "figure-title" ? "figure" : parts[1]=="label-title"?"label":parts[1];
   if (parts[2].StartsWith('@')) {
    var remote = external?.Find(parts[0],kind,parts[2][1..],link.Source,diagnostics);
    if (remote is null) { if(external is null)diagnostics.Add(new("DOC_REF_MISSING",$"Unknown external target: {parts[2]}",Source:link.Source)); continue; }
    if(automaticTitle){for(var child=link.Node.FirstChild;child is not null;){var next=child.NextSibling;child.Remove();child=next;}link.Node.AppendChild(new Markdig.Syntax.Inlines.LiteralInline(remote.Title));}
    link.Node.Url = remote.Url; page.Dependencies.Add(remote.Dependency); continue;
   }
   var target = index.Resolve(parts[0], kind, parts[2], link.Source, page);
   if (target is null) continue;
   if (automaticTitle) { for (var child = link.Node.FirstChild; child is not null;) { var next = child.NextSibling; child.Remove(); child = next; } link.Node.AppendChild(new Markdig.Syntax.Inlines.LiteralInline(target.Title)); }
   link.Node.Url = UrlPaths.Site(config.BasePath, target.Page.Route, target.Anchor);
   page.Dependencies.UnionWith(target.Page.Dependencies);
  }
 }
}
