using System.Text.RegularExpressions;
namespace DocForge;
public static class RstTables
{
 public static bool TryRender(SourceText source, int index, DiagnosticBag diagnostics, out RstRendered rendered)
 {
  rendered = null!; string border = source.Lines[index].Text;
  if (!Regex.IsMatch(border, @"^\s*={2,}(?:\s+={2,})+\s*$")) return false;
  var columns = Regex.Matches(border, "=+").Select(m => (Start:m.Index, Length:m.Length)).ToArray();
  var header = new List<MappedLine>(); var body = new List<MappedLine>(); bool divided = false, closed = false; int next = index + 1;
  for (; next < source.Lines.Count; next++) {
   var line = source.Lines[next];
   if (line.Text.Trim() == border.Trim()) { if (!divided) { divided = true; continue; } closed = true; next++; break; }
   if (line.Text.Trim().Length == 0) continue;
   (divided ? body : header).Add(line);
  }
  if (!closed || header.Count != 1) { diagnostics.Add(new("DOC_RST_TABLE_UNSUPPORTED", "Native simple tables require one header row, a divider, and a closing border.", Source: source.Position(index, 0))); return false; }
  var result = new List<MappedLine>();
  string Row(MappedLine line) {
   string[] cells = columns.Select(c => line.Text.Length <= c.Start ? "" : line.Text.Substring(c.Start, c==columns[^1] ? line.Text.Length-c.Start : Math.Min(c.Length, line.Text.Length - c.Start)).Trim()).ToArray();
   return "| " + string.Join(" | ", cells.Select(cell => RstInline.Convert(cell, new(line.Path, line.Line, 1), diagnostics, source.Substitutions).Replace("|", "\\|"))) + " |";
  }
  result.Add(header[0] with { Text = Row(header[0]) }); result.Add(source.Lines[index] with { Text = "| " + string.Join(" | ", columns.Select(_ => "---")) + " |" });
  result.AddRange(body.Select(line => line with { Text = Row(line) })); result.Add(source.Lines[index] with { Text = "" });
  rendered = new(source with { Lines = result }, next); return true;
 }
}
