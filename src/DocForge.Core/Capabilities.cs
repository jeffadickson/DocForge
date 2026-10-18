namespace DocForge;
public sealed record Capability(string Name, string Coverage, string Scope);
public static class Capabilities
{
 public static IReadOnlyList<Capability> Current => [
  new("Markdown","native","CommonMark via Markdig, tables, explicit heading labels and labeled footnotes."),
  new("reStructuredText","native subset","Underlined headings; source-mapped includes; single-line-cell simple tables; replace substitutions; numeric/named footnotes."),
  new("directives","native subset",string.Join(", ", NativeSyntax.Directives.Order(StringComparer.Ordinal))),
  new("language domains","native subset","Static Python/C/C++/JavaScript declarations. No Python introspection or complete C++ signature grammar."),
  new("themes","native","Versioned DocForge templates and explicit assets. Sphinx theme packages require the bridge."),
  new("math","literal fallback","Math content remains readable as TeX source; no full TeX typesetter is bundled."),
  new("Python extensions","explicit Sphinx bridge","Pinned Sphinx 9.1.0 whole-build subprocess integration; Python extensions do not run in the native document model."),
  new("migration assessment","static only","Unknown dynamic configuration and generated content remain unknown. Assessment never guarantees a build.")
 ];
 public static string Markdown() => "# Compatibility scope\n\n| Feature | Coverage | Scope |\n| --- | --- | --- |\n" + string.Join("\n", Current.Select(c => "| " + c.Name + " | " + c.Coverage + " | " + c.Scope.Replace("|","\\|") + " |")) + "\n";
}
