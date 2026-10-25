using System.Text.RegularExpressions;
namespace DocForge;
public static class ReStructuredTextFrontend
{
 public static DocPage Parse(SourceText source, DiagnosticBag diagnostics, BuildConfig? config = null)
 {
  var converted = Convert(source, diagnostics, config);
  var page = MarkdownFrontend.Parse(source.RelativePath, source.FullPath, converted.Text, diagnostics, converted);
  page.IsOrphan=converted.IsOrphan; page.ExcludeFromSearch=converted.ExcludeFromSearch;
  page.LocalSymbols.AddRange(converted.Symbols);
  page.SuggestedNavigation.AddRange(converted.Navigation); page.SuggestedNavigationDepth = converted.NavigationDepth; return page;
 }
 public static SourceText Convert(SourceText source, DiagnosticBag diagnostics, BuildConfig? config = null, int depth = 0, RstDocumentContext? document = null)
 {
  if (depth > 32) throw new DocForgeException("DOC_RST_DEPTH", "Directive nesting exceeds 32 levels.");
  if(depth==0 && config is not null)source=source with{Substitutions=new Dictionary<string,string>(config.Replacements.Concat(source.Substitutions).GroupBy(p=>p.Key,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.Last().Value),StringComparer.Ordinal)};
  source = RstPreparation.Prepare(source, diagnostics);
  var state = new RstState(config ?? new(), depth, document);
  var output = new List<MappedLine>(); var levels = state.Document.SectionLevels;
  string? pendingLabel = null;
  int fenceLength = 0;
  void Emit(string value, int line, int shift = 0) { var original = source.Origin(line); output.Add(original with { Text = value, ColumnOffset = original.ColumnOffset + shift }); }
  for (int i = 0; i < source.Lines.Count; i++)
  {
   string text = source.Lines[i].Text;
   int leadingTicks = text.TakeWhile(c => c == (char)96).Count();
   if (leadingTicks >= 3) { if (fenceLength == 0) fenceLength = leadingTicks; else if (leadingTicks >= fenceLength) fenceLength = 0; Emit(text, i); continue; }
   if (fenceLength > 0) { Emit(text, i); continue; }
   string trimmedComment=text.TrimStart();
   if(trimmedComment==".." || trimmedComment.StartsWith(".. ",StringComparison.Ordinal) && !Regex.IsMatch(trimmedComment,@"^\.\.\s+(?:[\w:-]+::|_|\[|\|)")){
    int commentIndent=text.Length-trimmedComment.Length;while(i+1<source.Lines.Count){string next=source.Lines[i+1].Text;if(!string.IsNullOrWhiteSpace(next)&&next.Length-next.TrimStart().Length<=commentIndent)break;i++;}continue;
   }
   if (RstTables.TryRender(source, i, diagnostics, out var table)) { output.AddRange(table.Source.Lines); i = table.Next - 1; continue; }
   if (Regex.IsMatch(text.Trim(), @"^\+[-=+]+\+$")) diagnostics.Add(new("DOC_RST_TABLE_UNSUPPORTED", "Grid tables require bridge mode in this revision.", Source: source.Position(i, 0)));
   if (RstDirectiveEngine.TryRender(source, i, state, diagnostics, out var block, pendingLabel)) { output.AddRange(block.Source.Lines); pendingLabel = null; i = block.Next - 1; continue; }
   var label = Regex.Match(text.Trim(), @"^\.\.\s+_([^:]+):\s*$");
   if (label.Success) {
    if (pendingLabel is not null) diagnostics.Add(new("DOC_RST_LABEL_UNSUPPORTED", "Multiple labels before one section require bridge mode in this revision.", Source: source.Position(i, 0)));
    pendingLabel = label.Groups[1].Value.Trim(); continue;
   }
   if (!text.TrimStart().StartsWith(".. ", StringComparison.Ordinal) && text.TrimEnd().EndsWith("::", StringComparison.Ordinal) && i + 1 < source.Lines.Count)
   {
    int next = i + 1; while (next < source.Lines.Count && source.Lines[next].Text.Trim().Length == 0) next++;
    int indent = text.Length - text.TrimStart().Length;
    if (next < source.Lines.Count && source.Lines[next].Text.Length - source.Lines[next].Text.TrimStart().Length > indent)
    {
     Emit(text.TrimEnd()[..^1], i); Emit("", i); var literal = new List<MappedLine>();
     while (next < source.Lines.Count) { var row = source.Lines[next]; if (row.Text.Trim().Length > 0 && row.Text.Length - row.Text.TrimStart().Length <= indent) break; literal.Add(row); next++; }
     int dedent = literal.Where(l => l.Text.Trim().Length > 0).Min(l => l.Text.Length - l.Text.TrimStart().Length);
     int ticks = Math.Max(3, literal.Select(l => l.Text.Split((char)96).Length).DefaultIfEmpty(3).Max()); string fence = new((char)96, ticks);
     Emit(fence, i); output.AddRange(literal.Select(l => l with { Text = l.Text.Length >= dedent ? l.Text[dedent..] : "", ColumnOffset = l.ColumnOffset + dedent })); Emit(fence, i); Emit("", i); i = next - 1; continue;
    }
   }
   if(text.Trim().Length>=4 && text.Trim().All(c=>c==text.Trim()[0]) && "-_=+*#~".Contains(text.Trim()[0]) && (i==0 || string.IsNullOrWhiteSpace(source.Lines[i-1].Text)) && (i+1==source.Lines.Count || string.IsNullOrWhiteSpace(source.Lines[i+1].Text))){Emit("---",i);continue;}
   bool overlined=false;
   if (i + 2 < source.Lines.Count && IsUnderline(text, source.Lines[i + 1].Text.Trim().Length) && source.Lines[i + 2].Text.Trim() == text.Trim()) { overlined=true;i++; text = source.Lines[i].Text; }
   if (i + 1 < source.Lines.Count && text.Trim().Length > 0 && IsUnderline(source.Lines[i + 1].Text, text.Trim().Length))
   {
    char style = source.Lines[i + 1].Text.Trim()[0]; if (!levels.TryGetValue((style,overlined), out int level)) levels[(style,overlined)] = level = levels.Count + 1;
    string prefix = new string('#', Math.Min(6, level)) + " "; Emit(prefix + RstInline.Convert(text.Trim(),source.Position(i,0),diagnostics,source.Substitutions,source.NamedLinks,source.RelativePath,source.DocsetPrefix) + (pendingLabel is null ? "" : " {#" + pendingLabel + "}"), i, -prefix.Length); pendingLabel = null; i++; continue;
   }
   if (Regex.IsMatch(text.TrimStart(), @"^\.\.\s+[\w:-]+::")) diagnostics.Add(new("DOC_RST_UNSUPPORTED", $"Unsupported reStructuredText directive: {text.Trim()}", Source: source.Position(i, 0)));
   Emit(RstInline.Convert(text, source.Position(i, 0), diagnostics, source.Substitutions,source.NamedLinks,source.RelativePath,source.DocsetPrefix), i);
  }
  if (pendingLabel is not null) diagnostics.Add(new("DOC_RST_LABEL_UNSUPPORTED", "A section label must precede a supported heading.", Source: source.Position(Math.Max(0, source.Lines.Count - 1), 0)));
  return source with { Lines = output, Navigation = state.Navigation, NavigationDepth = state.NavigationDepth, Symbols = state.Symbols };
 }
 public static bool IsUnderline(string text, int length)
 {
  string value = text.Trim(); return value.Length >= Math.Max(3, length) && value.All(c => c == value[0]) && "=~-^+*#".Contains(value[0]);
 }
}
