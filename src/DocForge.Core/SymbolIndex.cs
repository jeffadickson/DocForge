using System.Text;
namespace DocForge;
public sealed record SymbolTarget(DocPage Page, string Anchor, string Title, SourcePosition Source);
public sealed class SymbolIndex
{
 private readonly Dictionary<SymbolKey, List<SymbolTarget>> symbols = [];
 private readonly BuildConfig config;
 private readonly DiagnosticBag diagnostics;
 public SymbolIndex(BuildConfig config, DiagnosticBag diagnostics) { this.config = config; this.diagnostics = diagnostics; }
 public SymbolKey Key(string domain, string kind, string name, DocPage? page = null) => new((page?.Scope?.Project ?? config.Project).Normalize(), (page?.Scope?.Version ?? config.Version).Normalize(), (page?.Scope?.Locale ?? config.Locale).Normalize(), domain.Normalize(), kind.Normalize(), name.Normalize(NormalizationForm.FormC));
 public void Add(SymbolKey key, SymbolTarget target, bool allowAmbiguity = false)
 {
  if (!symbols.TryGetValue(key, out var values)) symbols[key] = values = [];
  if (!allowAmbiguity && values.Count > 0 && !values.Any(v => v.Page == target.Page && v.Anchor == target.Anchor))
   diagnostics.Add(new("DOC_LABEL_DUPLICATE", $"Duplicate symbol: {key.Domain}:{key.Kind}:{key.Name}", Source: target.Source, Related: values.Select(v => v.Source).ToArray()));
  if (!values.Any(v => v.Page == target.Page && v.Anchor == target.Anchor)) values.Add(target);
 }
 public void Register(DocPage page)
 {
  var source = new SourcePosition(page.RelativePath, 1, 1);
  Add(Key("std", "doc", page.RelativePath, page), new(page, "", page.Title, source));
  Add(Key("std", "doc", PathRules.Portable(Path.ChangeExtension(page.RelativePath, null)), page), new(page, "", page.Title, source));
  foreach (var heading in page.Headings)
  {
   var target = new SymbolTarget(page, heading.Id, heading.Title, heading.Source);
   Add(Key("std", "label", page.RelativePath + "#" + heading.Id, page), target);
   if (heading.Explicit) Add(Key("std", "label", heading.Id, page), target);
  }
 }
 public void RegisterLocalSymbols(DocPage page) { foreach (var symbol in page.LocalSymbols) Add(Key(symbol.Domain, symbol.Kind, symbol.Name, page), new(page, symbol.Anchor, symbol.Title, symbol.Source), symbol.Alias); }
 public SymbolTarget? Resolve(string domain, string kind, string name, SourcePosition source, DocPage? page = null)
 {
  // Canonical XML IDs, including parameterless method IDs, always win over shorthand groups.
  if (!symbols.TryGetValue(Key(domain, kind, name, page), out var values) && !(domain=="dotnet" && kind=="member" && symbols.TryGetValue(Key(domain,"overload",name,page),out values))) { diagnostics.Add(new("DOC_REF_MISSING", $"Unknown target: {domain}:{kind}:{name}", Source: source)); return null; }
  if (values.Count != 1) { diagnostics.Add(new("DOC_REF_AMBIGUOUS", $"Qualify ambiguous target: {domain}:{kind}:{name}", Source: source, Related: values.Select(v => v.Source).ToArray())); return null; }
  return values[0];
 }
 public IReadOnlyDictionary<SymbolKey, List<SymbolTarget>> Entries => symbols;
}
