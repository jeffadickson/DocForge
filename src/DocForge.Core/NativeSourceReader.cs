using System.Text.RegularExpressions;
namespace DocForge;
public static class NativeSourceReader
{
 public static SourceText Read(ResolvedBuild build, InputSnapshot snapshot, string root)
 {
  var dependencies = new HashSet<string>(StringComparer.Ordinal);
  var chain = new List<string>();
  IReadOnlyList<MappedLine> Expand(string file,IReadOnlyDictionary<string,string>? selection=null)
  {
   string canonical = PathRules.Canonical(file);
   if (chain.Contains(canonical, PathRules.Comparison == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)) throw new DocForgeException("DOC_INCLUDE_CYCLE", "Include cycle: " + string.Join(" -> ", chain.Append(canonical).Select(p => PathRules.Portable(Path.GetRelativePath(build.SourceRoot, p)))));
   if(chain.Count>=64)throw new DocForgeException("DOC_INCLUDE_DEPTH","Include nesting exceeds 64 files.");
   chain.Add(canonical); dependencies.Add(canonical);
   var source = SourceText.From(Path.GetRelativePath(build.SourceRoot, canonical), canonical, snapshot.ReadText(canonical)); if(selection is not null){IncludedText.Encoding(selection);source=source with{Lines=IncludedText.Markers(IncludedText.Lines(source.Lines,selection),selection)};}
   var output = new List<MappedLine>(); int? literalIndent = null; int fence=0;
   for (int i = 0; i < source.Lines.Count; i++)
   {
    var line = source.Lines[i]; string trimmed = line.Text.TrimStart(); int indent = line.Text.Length - trimmed.Length;
    int ticks=trimmed.TakeWhile(c=>c==(char)96).Count();
    if(ticks>=3){fence=fence==0?ticks:ticks>=fence?0:fence;output.Add(line);continue;}
    if(fence>0){output.Add(line);continue;}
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
    var includeOptions=ReadOptions(source,ref i,indent);
    foreach(string key in includeOptions.Keys)if(key is not ("start-line" or "end-line" or "start-after" or "end-before" or "encoding" or "literal" or "code"))throw new DocForgeException("DOC_RST_OPTION_UNSUPPORTED",$"Unsupported include option: {key}",new(line.Path,line.Line,1));
    string target = Resolve(build, Path.GetDirectoryName(canonical)!, include.Groups[1].Value.Trim());
    if(includeOptions.ContainsKey("literal")||includeOptions.ContainsKey("code")){
     if(includeOptions.ContainsKey("literal")&&includeOptions.ContainsKey("code"))throw new DocForgeException("DOC_RST_OPTION_UNSUPPORTED","include literal and code cannot be combined.");
     if(includeOptions.TryGetValue("literal",out string? flag)&&flag.Length>0)throw new DocForgeException("DOC_RST_OPTION_UNSUPPORTED","include literal is a flag.");
     var literalOptions=new Dictionary<string,string>(includeOptions,StringComparer.Ordinal);
     literalOptions.Remove("literal");literalOptions.Remove("code");literalOptions.Remove("start-line");literalOptions.Remove("end-line");literalOptions.Remove("start-after");literalOptions.Remove("end-before");
     literalOptions["language"]=includeOptions.GetValueOrDefault("code")??"";
     dependencies.Add(target);IncludedText.Encoding(includeOptions);
     var included=SourceText.From(Path.GetRelativePath(build.SourceRoot,target),target,snapshot.ReadText(target));
     var selected=IncludedText.Markers(IncludedText.Lines(included.Lines,includeOptions),includeOptions);
     string literalFence=new((char)96,Math.Max(3,selected.Select(l=>l.Text.Split((char)96).Length).DefaultIfEmpty(3).Max()));
     if(!Regex.IsMatch(literalOptions["language"],@"^[\w+-]*$"))throw new DocForgeException("DOC_LITERAL_LANGUAGE","Invalid code language name.");
     output.Add(line with{Text=literalFence+literalOptions["language"]});output.AddRange(selected);output.Add(line with{Text=literalFence});literalIndent=null;continue;
    }
    foreach (var child in Expand(target,includeOptions)) output.Add(child with { Text = new string(' ', indent) + child.Text, ColumnOffset = child.ColumnOffset - indent });
   }
   chain.RemoveAt(chain.Count - 1); return output;
  }
  return new(PathRules.Portable(Path.GetRelativePath(build.SourceRoot, root)), root, Expand(root), dependencies);
 }
 public static IReadOnlyDictionary<string,string> ReadOptions(SourceText source,ref int index,int indent)
 {
  var options=new Dictionary<string,string>(StringComparer.Ordinal);
  while(index+1<source.Lines.Count){
   string next=source.Lines[index+1].Text;if(string.IsNullOrWhiteSpace(next)){index++;continue;}
   int leading=next.Length-next.TrimStart().Length;if(leading<=indent)break;
   var match=Regex.Match(next,@"^\s+:([\w-]+):\s*(.*?)\s*$");if(!match.Success)break;
   if(!options.TryAdd(match.Groups[1].Value,match.Groups[2].Value))throw new DocForgeException("DOC_RST_OPTION_DUPLICATE",$"Duplicate option: {match.Groups[1].Value}");index++;
  }
  return options;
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
