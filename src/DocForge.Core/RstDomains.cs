using System.Text.RegularExpressions;
namespace DocForge;
public static class RstDomains
{
 public static readonly IReadOnlyDictionary<string,string> Roles = new Dictionary<string,string>(StringComparer.Ordinal) {
  ["py:func"]="py:function", ["py:class"]="py:class", ["py:meth"]="py:method", ["py:mod"]="py:module", ["py:attr"]="py:attribute",
  ["cpp:func"]="cpp:function", ["cpp:class"]="cpp:class", ["cpp:struct"]="cpp:struct", ["c:func"]="c:function", ["c:type"]="c:type", ["js:func"]="js:function", ["js:class"]="js:class"
 };
 public static bool Render(SourceText source, RstDirective d, RstState state, DiagnosticBag diagnostics, out SourceText result)
 {
  result = null!; string[] parts = d.Name.Split(':', 2);
  if (parts.Length != 2 || parts[0] is not ("py" or "cpp" or "c" or "js") || parts[1] is not ("function" or "class" or "struct" or "method" or "module" or "attribute" or "type")) return false;
  RstDirectiveEngine.CheckOptions(d, []);
  string signature = d.Argument.Trim(); var nameMatch = Regex.Match(signature, @"([A-Za-z_][\w.:]*)(?:\s*\(.*\))?$");
  if (!nameMatch.Success) throw new DocForgeException("DOC_DOMAIN_SIGNATURE", $"Unsupported static domain signature: {signature}");
  string bare = nameMatch.Groups[1].Value;
  if (parts[1] == "module") state.Modules[parts[0]] = bare;
  else if (!bare.Contains('.') && !bare.Contains("::", StringComparison.Ordinal) && state.Modules.TryGetValue(parts[0], out string? module)) bare = module + "." + bare;
  string canonical = parts[1] is "function" or "method" && signature.Contains('(') ? bare + signature[signature.IndexOf('(')..] : bare;
  string id = "object-" + RenderCache.HashText(d.Name + ":" + canonical)[..24];
  var position = new SourcePosition(d.Header.Path, d.Header.Line, 1);
  state.Symbols.Add(new(parts[0], parts[1], canonical, id, signature, position));
  if (canonical != bare) state.Symbols.Add(new(parts[0], parts[1], bare, id, signature, position, true));
  var lines = new List<MappedLine> { d.Header with { Text = "### " + new string((char)96, 1) + signature + new string((char)96, 1) + " {#" + id + "}" }, d.Header with { Text = "" } };
  var converted = ReStructuredTextFrontend.Convert(source with { Lines = d.Body }, diagnostics, state.Config, state.Depth + 1, state.Document); lines.AddRange(converted.Lines); state.Symbols.AddRange(converted.Symbols);
  result = source with { Lines = lines }; return true;
 }
}
