namespace DocForge;
public sealed class PageTargets
{
 private readonly Dictionary<string, DocPage> pages = new(StringComparer.Ordinal);
 public PageTargets(IEnumerable<DocPage> documents, DiagnosticBag diagnostics)
 {
  foreach (var page in documents)
   if (!pages.TryAdd(page.RelativePath, page)) diagnostics.Add(new("DOC_PAGE_DUPLICATE", $"Duplicate source page: {page.RelativePath}", Source: new(page.RelativePath, 1, 1)));
 }
 public DocPage? Find(string path) => pages.GetValueOrDefault(PathRules.Portable(path)) ?? pages.Values.FirstOrDefault(p => p.Route == PathRules.Portable(path));
 public static bool FragmentExists(DocPage target, string fragment, SourcePosition source, DiagnosticBag diagnostics)
 {
  if (fragment.Length == 0 || (target.Headings.Any(h => h.Id == fragment.Normalize()) || target.LocalSymbols.Any(s => s.Anchor == fragment.Normalize()))) return true;
  diagnostics.Add(new("DOC_REF_MISSING", $"Unknown anchor {fragment} in {target.RelativePath}.", Source: source)); return false;
 }
}
