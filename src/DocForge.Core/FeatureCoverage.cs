namespace DocForge;
public sealed record FeatureBoundary(string Feature,string Status,string Contract,string Limitation);
public static class FeatureCoverage
{
 public static IReadOnlyList<FeatureBoundary> Current { get; } = [
  new("native-markdown","implemented","Markdig 1.4.1 + DocForge labels/xref","Acceptance is fixture scoped; original-page migration assertions have explicit adaptations."),
  new("native-rest","subset","DocForge reST subset revision 2; bounded selected includes, named links, remote badges, static tabs and configuration values","Grid tables, runtime autodoc and arbitrary Sphinx extensions require bridge."),
  new("bridge","implemented","Sphinx 9.1.0 whole-build","Explicit interpreter/artifact lock; arbitrary project code runs with caller permissions."),
  new("api","subset","Roslyn 5.9.0; explicit CSharp sources and metadata references","Opt-in override/interface/cref inheritdoc, namespace/attribute filters and explicit CSharp versions. No MSBuild evaluation, source generators or inheritdoc XPath selection."),
  new("rich-content","subset","reST tab-set/tab-item, mermaid/graphviz source, numbered figures, TeX source","Expandable static sections and readable diagram/math source; no bundled visual typesetter or execution."),
  new("plugins","experimental","IDocForgePlugin contract 1","Trusted managed transforms; dependency declarations required for cache reuse."),
  new("external-inventory","implemented","Sphinx inventory v2; @inventory/name selection","Pinned local bytes; explicit HTTPS refresh, no implicit network.")
 ];
}
