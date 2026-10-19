using System.Text.RegularExpressions;
namespace DocForge;
public static class NativeSourceReader
{
 public static SourceText Read(ResolvedBuild build, InputSnapshot snapshot, string root)
 {
  var dependencies = new HashSet<string>(StringComparer.Ordinal);
  var chain = new List<string>();
  IReadOnlyList<MappedLine> Expand(string file)
  {
   string canonical = PathRules.Canonical(file);
   if (chain.Contains(canonical, PathRules.Comparison == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)) throw new DocForgeException("DOC_INCLUDE_CYCLE", "Include cycle: " + string.Join(" -> ", chain.Append(canonical).Select(p => PathRules.Portable(Path.GetRelativePath(build.SourceRoot, p)))));
   chain.Add(canonical); dependencies.Add(canonical);
   var source = SourceText.From(Path.GetRelativePath(build.SourceRoot, canonical), canonical, snapshot.ReadText(canonical)); var output = new List<MappedLine>(); int? literalIndent = null;
   for (int i = 0; i < source.Lines.Count; i++)
   {
    var line = source.Lines[i]; string trimmed = line.Text.TrimStart(); int indent = line.Text.Length - trimmed.Length;
    if (literalIndent is int scope && (trimmed.Length == 0 || indent > scope)) { output.Add(line); continue; }
    literalIndent = null;
    if (Regex.IsMatch(trimmed, @"^\.\.\s+(code|code-block|sourcecode|literalinclude|parsed-literal)::") || (!trimmed.StartsWith(".. ", StringComparison.Ordinal) && trimmed.EndsWith("::", StringComparison.Ordinal))) literalIndent = indent;
    var include = Regex.Match(trimmed, @"^\.\.\s+include::\s*(.+?)\s*$");
    var literal = Regex.Match(trimmed, @"^\.\.\s+literalinclude::\s*(.+?)\s*$");
    if (literal.Success) {
     var options = new Dictionary<string,string>(StringComparer.Ordinal);
     while (i + 1 < source.Lines.Count) {
      string next = source.Lines[i + 1].Text; var option = Regex.Match(next, @"^\s+:([\w-]+):\s*(.*?)\s*$");
      if (next.Trim().Length == 0) { i++; continue; }
      if (!option.Success) break;
      if (!options.TryAdd(option.Groups[1].Value, option.Groups[2].Value)) throw new DocForgeException("DOC_RST_OPTION_DUPLICATE", $"Duplicate option: {option.Groups[1].Value}"); i++;
     }
     output.AddRange(LiteralIncludes.Expand(build, snapshot, line, literal.Groups[1].Value.Trim(), options, dependencies)); literalIndent = null; continue;
    }
    if (!include.Success) { output.Add(line); continue; }
    string target = Resolve(build, Path.GetDirectoryName(canonical)!, include.Groups[1].Value.Trim());
    foreach (var child in Expand(target)) output.Add(child with { Text = new string(' ', indent) + child.Text, ColumnOffset = child.ColumnOffset - indent });
   }
   chain.RemoveAt(chain.Count - 1); return output;
  }
  return new(PathRules.Portable(Path.GetRelativePath(build.SourceRoot, root)), root, Expand(root), dependencies);
 }
 public static string Resolve(ResolvedBuild build, string directory, string path)
 {
  if (Path.IsPathRooted(path)) throw new DocForgeException("DOC_INCLUDE_ABSOLUTE", "Includes require relative paths.");
  string full = PathRules.Canonical(Path.GetFullPath(path, directory));
  if (!PathRules.Contains(build.SourceRoot, full) && !build.Config.IncludeRoots.Any(root => PathRules.Contains(Path.GetFullPath(root, build.Directory), full))) throw new DocForgeException("DOC_INCLUDE_ROOT", $"Include is outside allowed roots: {path}");
  if(!File.Exists(full))throw new DocForgeException("DOC_INCLUDE_MISSING",$"Included file does not exist: {path}");
  return full;
 }
}
