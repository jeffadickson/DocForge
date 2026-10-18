using System.Text.RegularExpressions;
namespace DocForge;
public sealed record RstDirective(string Name, string Argument, MappedLine Header, IReadOnlyDictionary<string,string> Options, IReadOnlyList<MappedLine> Body, int Next);
public sealed record RstRendered(SourceText Source, int Next);
public sealed class RstState(BuildConfig config, int depth)
{
 public BuildConfig Config { get; } = config;
 public int Depth { get; } = depth;
}
public static class RstDirectiveEngine
{
 private static readonly HashSet<string> Admonitions = ["note", "warning", "tip", "caution", "attention", "danger", "error", "hint", "important", "admonition"];
 public static bool Read(SourceText source, int index, out RstDirective directive)
 {
  var header = source.Lines[index]; var match = Regex.Match(header.Text, @"^(\s*)\.\.\s+([\w:-]+)::\s*(.*?)\s*$"); directive = null!;
  if (!match.Success) return false;
  int indent = match.Groups[1].Value.Length, next = index + 1; var raw = new List<MappedLine>();
  while (next < source.Lines.Count) { var line = source.Lines[next]; if (line.Text.Trim().Length > 0 && line.Text.Length - line.Text.TrimStart().Length <= indent) break; raw.Add(line); next++; }
  int dedent = raw.Where(l => l.Text.Trim().Length > 0).Select(l => l.Text.Length - l.Text.TrimStart().Length).DefaultIfEmpty(0).Min();
  var body = raw.Select(l => l with { Text = l.Text.Length >= dedent ? l.Text[dedent..] : "", ColumnOffset = l.ColumnOffset + dedent }).ToList();
  var options = new Dictionary<string,string>(StringComparer.Ordinal);
  while (body.Count > 0) {
   if (body[0].Text.Trim().Length == 0) { body.RemoveAt(0); continue; }
   var option = Regex.Match(body[0].Text, @"^:([\w-]+):\s*(.*?)\s*$"); if (!option.Success) break;
   if (!options.TryAdd(option.Groups[1].Value, option.Groups[2].Value)) throw new DocForgeException("DOC_RST_OPTION_DUPLICATE", $"Duplicate option: {option.Groups[1].Value}"); body.RemoveAt(0);
  }
  directive = new(match.Groups[2].Value.ToLowerInvariant(), match.Groups[3].Value, header, options, body, next); return true;
 }
 public static bool TryRender(SourceText source, int index, RstState state, DiagnosticBag diagnostics, out RstRendered rendered)
 {
  rendered = null!; if (!Read(source, index, out var d)) return false;
  var lines = new List<MappedLine>();
  void Emit(string text) => lines.Add(d.Header with { Text = text });
  if (Admonitions.Contains(d.Name))
  {
   CheckOptions(d, []);
   string title = d.Name == "admonition" ? d.Argument : char.ToUpperInvariant(d.Name[0]) + d.Name[1..];
   Emit("<aside class=\"admonition " + d.Name + "\" role=\"note\"><p class=\"admonition-title\">" + HtmlRenderer.Escape(title) + "</p>"); Emit("");
   var body = d.Body.ToList(); if (d.Name != "admonition" && d.Argument.Length > 0) body.Insert(0, d.Header with { Text = d.Argument });
   var converted = ReStructuredTextFrontend.Convert(source with { Lines = body }, diagnostics, state.Config, state.Depth + 1);
   lines.AddRange(converted.Lines); Emit(""); Emit("</aside>"); Emit("");
  }
  else if (d.Name == "image")
  {
   CheckOptions(d, ["alt"]); string alt = d.Options.GetValueOrDefault("alt") ?? "";
   Emit("![" + Label(alt) + "](" + d.Argument.Replace(" ", "%20") + ")"); Emit("");
  }
  else return false;
  rendered = new(source with { Lines = lines }, d.Next); return true;
 }
 public static void CheckOptions(RstDirective d, string[] allowed)
 {
  foreach (string option in d.Options.Keys) if (!allowed.Contains(option, StringComparer.Ordinal)) throw new DocForgeException("DOC_RST_OPTION_UNSUPPORTED", $"Unsupported {d.Name} option: {option}", new(d.Header.Path, d.Header.Line, 1));
 }
 public static string Label(string text) => text.Replace("[", "\\[").Replace("]", "\\]");
}
