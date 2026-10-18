using System.Text.RegularExpressions;
namespace DocForge;
public static class ReStructuredTextFrontend
{
 public static DocPage Parse(SourceText source, DiagnosticBag diagnostics, BuildConfig? config = null)
 {
  var converted = Convert(source, diagnostics, config);
  return MarkdownFrontend.Parse(source.RelativePath, source.FullPath, converted.Text, diagnostics, converted);
 }
 public static SourceText Convert(SourceText source, DiagnosticBag diagnostics, BuildConfig? config = null)
 {
  var output = new List<MappedLine>(); var levels = new Dictionary<char,int>();
  void Emit(string value, int line, int shift = 0) { var original = source.Origin(line); output.Add(original with { Text = value, ColumnOffset = original.ColumnOffset + shift }); }
  for (int i = 0; i < source.Lines.Count; i++)
  {
   string text = source.Lines[i].Text;
   if (i + 1 < source.Lines.Count && text.Trim().Length > 0 && IsUnderline(source.Lines[i + 1].Text, text.Trim().Length))
   {
    char style = source.Lines[i + 1].Text.Trim()[0]; if (!levels.TryGetValue(style, out int level)) levels[style] = level = levels.Count + 1;
    string prefix = new string('#', Math.Min(6, level)) + " "; Emit(prefix + text.Trim(), i, -prefix.Length); i++; continue;
   }
   if (Regex.IsMatch(text.TrimStart(), @"^\.\.\s+[\w:-]+::")) diagnostics.Add(new("DOC_RST_UNSUPPORTED", $"Unsupported reStructuredText directive: {text.Trim()}", Source: source.Position(i, 0)));
   Emit(text, i);
  }
  return source with { Lines = output };
 }
 public static bool IsUnderline(string text, int length)
 {
  string value = text.Trim(); return value.Length >= Math.Max(3, length) && value.All(c => c == value[0]) && "=~-^+*#".Contains(value[0]);
 }
}
