using System.Text.RegularExpressions;
namespace DocForge;
public static class ReStructuredTextFrontend
{
 public static DocPage Parse(string relative, string full, string text, DiagnosticBag diagnostics)
 {
  string[] lines = text.Replace("\r\n", "\n").Split('\n'); var output = new List<string>(); var levels = new Dictionary<char,int>();
  for (int i = 0; i < lines.Length; i++)
  {
   if (i + 1 < lines.Length && lines[i].Trim().Length > 0 && IsUnderline(lines[i + 1], lines[i].Trim().Length))
   {
    char style = lines[i + 1].Trim()[0]; if (!levels.TryGetValue(style, out int level)) levels[style] = level = levels.Count + 1;
    output.Add(new string('#', Math.Min(6, level)) + " " + lines[i].Trim()); i++; continue;
   }
   if (Regex.IsMatch(lines[i].TrimStart(), @"^\.\.\s+[\w:-]+::")) diagnostics.Add(new("DOC_RST_UNSUPPORTED", $"Unsupported reStructuredText directive: {lines[i].Trim()}", Source: new(relative, i + 1, 1)));
   output.Add(lines[i]);
  }
  return MarkdownFrontend.Parse(relative, full, string.Join("\n", output), diagnostics);
 }
 public static bool IsUnderline(string text, int length)
 {
  string value = text.Trim(); return value.Length >= Math.Max(3, length) && value.All(c => c == value[0]) && "=~-^+*#".Contains(value[0]);
 }
}
