using System.Text.RegularExpressions;
namespace DocForge;
public static class LiteralIncludes
{
 public static IReadOnlyList<MappedLine> Expand(ResolvedBuild build, InputSnapshot snapshot, MappedLine directive, string argument, IReadOnlyDictionary<string,string> options, HashSet<string> dependencies)
 {
  IncludedText.Encoding(options);
  string target = NativeSourceReader.Resolve(build, Path.GetDirectoryName(directive.FullPath)!, argument);
  dependencies.Add(target); var content = SourceText.From(Path.GetRelativePath(build.SourceRoot, target), target, snapshot.ReadText(target));
  if(content.Lines.Count>0&&content.Lines[^1].Text.Length==0)content=content with{Lines=content.Lines.Take(content.Lines.Count-1).ToArray()};
  string language = options.GetValueOrDefault("language") ?? "";
  if (!Regex.IsMatch(language, @"^[\w+-]*$")) throw new DocForgeException("DOC_LITERAL_LANGUAGE", "Invalid code language name.");
  foreach (string option in options.Keys) if (option is not ("language" or "lines" or "caption" or "start-at" or "start-after" or "end-at" or "end-before" or "dedent" or "prepend" or "append" or "encoding")) throw new DocForgeException("DOC_RST_OPTION_UNSUPPORTED", $"Unsupported literalinclude option: {option}", new(directive.Path, directive.Line, 1));
  content=content with{Lines=IncludedText.Markers(content.Lines,options,true)};
  var selected = new SortedSet<int>();
  if (options.TryGetValue("lines", out var selection))
  {
   foreach (string part in selection.Split(','))
   {
    var range = Regex.Match(part.Trim(), @"^(\d+)(?:-(\d*))?$"); if (!range.Success) throw new DocForgeException("DOC_LITERAL_LINES", "Use one-based line numbers or ranges.");
    if(!int.TryParse(range.Groups[1].Value,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int start))throw new DocForgeException("DOC_LITERAL_LINES","Literalinclude line number exceeds the supported range.");
    int end=start;
    if(range.Groups[2].Success && range.Groups[2].Value.Length==0)end=content.Lines.Count;
    else if(range.Groups[2].Success && !int.TryParse(range.Groups[2].Value,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out end))throw new DocForgeException("DOC_LITERAL_LINES","Literalinclude end line exceeds the supported range.");
    if (start < 1 || end < start || end > content.Lines.Count) throw new DocForgeException("DOC_LITERAL_LINES", "Literalinclude line range is outside the source.");
    for (int i = start; i <= end; i++) selected.Add(i - 1);
   }
  }
  else foreach (int i in Enumerable.Range(0, content.Lines.Count)) selected.Add(i);
  var rendered=IncludedText.Affix(IncludedText.Dedent(selected.Select(i => content.Lines[i]).ToArray(),options),options,directive);
  string fence = new((char)96, Math.Max(3, rendered.Select(l => LongestRun(l.Text, (char)96) + 1).DefaultIfEmpty(3).Max()));
  var output = new List<MappedLine>();
  if (options.TryGetValue("caption", out var caption)) output.Add(directive with { Text = "**" + RstDirectiveEngine.Label(caption) + "**" });
  output.Add(directive with { Text = fence + language });
  output.AddRange(rendered); output.Add(directive with { Text = fence }); output.Add(directive with { Text = "" });
  return output;
 }
 private static int LongestRun(string text, char marker) { int max = 0, current = 0; foreach (char c in text) { current = c == marker ? current + 1 : 0; max = Math.Max(max, current); } return max; }
}
