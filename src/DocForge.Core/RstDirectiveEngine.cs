using System.Text.RegularExpressions;
namespace DocForge;
public sealed record RstDirective(string Name, string Argument, MappedLine Header, IReadOnlyDictionary<string,string> Options, IReadOnlyList<MappedLine> Body, int Next);
public sealed record RstRendered(SourceText Source, int Next);
public sealed class RstDocumentContext
{
 public Dictionary<(char,bool),int> SectionLevels {get;}=[];
 public Dictionary<string,string> Modules { get; } = new(StringComparer.Ordinal);
 public int FigureNumber { get; set; }
}
public sealed class RstState(BuildConfig config, int depth, RstDocumentContext? document = null)
{
 public BuildConfig Config { get; } = config;
 public int Depth { get; } = depth;
 public List<LocalSymbolDefinition> Symbols { get; } = [];
 public List<NavigationEntry> Navigation { get; } = [];
 public int NavigationDepth { get; set; } = 1;
 public RstDocumentContext Document { get; } = document ?? new();
 public Dictionary<string,string> Modules => Document.Modules;
 public int FigureNumber { get => Document.FigureNumber; set => Document.FigureNumber=value; }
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
   var option = Regex.Match(body[0].Text, @"^:([\w-]+):(?=\s|$)\s*(.*?)\s*$"); if (!option.Success) break;
   if (!options.TryAdd(option.Groups[1].Value, option.Groups[2].Value)) throw new DocForgeException("DOC_RST_OPTION_DUPLICATE", $"Duplicate option: {option.Groups[1].Value}"); body.RemoveAt(0);
  }
  directive = new(match.Groups[2].Value.ToLowerInvariant(), match.Groups[3].Value, header, options, body, next); return true;
 }
 public static bool TryRender(SourceText source, int index, RstState state, DiagnosticBag diagnostics, out RstRendered rendered, string? label = null)
 {
  rendered = null!; if (!Read(source, index, out var d)) return false;
  var lines = new List<MappedLine>();
  void Emit(string text) => lines.Add(d.Header with { Text = text });
  if (d.Name is "tab-set" or "tab-item" or "tabs" or "tab")
  {
   CheckOptions(d,[]);
   if(d.Name is "tab-item" or "tab" && string.IsNullOrWhiteSpace(d.Argument))throw new DocForgeException("DOC_TAB_TITLE","tab-item requires a visible title.",new(d.Header.Path,d.Header.Line,1));
   Emit(d.Name is "tab-set" or "tabs"?"<section class=\"tab-set\" aria-label=\"Alternative content\">":"<details class=\"tab-item\" open><summary>"+HtmlRenderer.Escape(d.Argument)+"</summary>"); Emit("");
   var converted=ReStructuredTextFrontend.Convert(source with {Lines=d.Body},diagnostics,state.Config,state.Depth+1,state.Document);
   lines.AddRange(converted.Lines); state.Symbols.AddRange(converted.Symbols); Emit(""); Emit(d.Name is "tab-set" or "tabs"?"</section>":"</details>"); Emit("");
  }
  else if (Admonitions.Contains(d.Name))
  {
   CheckOptions(d, ["class"]);
   string extra=RstCssClasses.Read(d.Options.GetValueOrDefault("class"));
   string title = d.Name == "admonition" ? d.Argument : char.ToUpperInvariant(d.Name[0]) + d.Name[1..];
   Emit("<aside class=\"admonition " + d.Name + extra + "\" role=\"note\"><p class=\"admonition-title\">" + HtmlRenderer.Escape(title) + "</p>"); Emit("");
   var body = d.Body.ToList(); if (d.Name != "admonition" && d.Argument.Length > 0) body.Insert(0, d.Header with { Text = d.Argument });
   var converted = ReStructuredTextFrontend.Convert(source with { Lines = body }, diagnostics, state.Config, state.Depth + 1, state.Document);
   lines.AddRange(converted.Lines); state.Symbols.AddRange(converted.Symbols); Emit(""); Emit("</aside>"); Emit("");
  }
  else if(d.Name=="code-annotations")
  {
   CheckOptions(d,[]); Emit("<aside class=\"code-annotations\" aria-label=\"Code annotations\"><ol>");
   foreach(var item in d.Body.Where(l=>l.Text.Trim().Length>0))Emit("<li>"+HtmlRenderer.Escape(item.Text.Trim())+"</li>");
   Emit("</ol></aside>"); Emit("");
  }
  else if(d.Name is "mermaid" or "graphviz")
  {
   CheckOptions(d,["caption"]);
   string title=d.Options.GetValueOrDefault("caption")??(d.Name+" diagram source");
   Emit("<figure class=\"diagram-source\"><figcaption>"+HtmlRenderer.Escape(title)+"</figcaption><pre><code>"+HtmlRenderer.Escape(string.Join("\n",new[]{d.Argument}.Concat(d.Body.Select(l=>l.Text))).Trim())+"</code></pre></figure>"); Emit("");
  }
  else if (d.Name is "code" or "code-block" or "sourcecode")
  {
   CheckOptions(d, ["caption","dedent","name"]); string language = d.Argument.Trim();
   if (!Regex.IsMatch(language, @"^[\w+-]*$")) throw new DocForgeException("DOC_RST_LANGUAGE", "Invalid code-block language.");
   int ticks = Math.Max(3, d.Body.Select(l => l.Text.Split((char)96).Length).DefaultIfEmpty(3).Max());
   string fence = new((char)96, ticks);
   if (d.Options.TryGetValue("caption", out var caption)) { Emit("**" + Label(caption) + "**"); Emit(""); }
   string? codeName=d.Options.GetValueOrDefault("name")??label;
   if(codeName is not null){if(string.IsNullOrWhiteSpace(codeName)||codeName.Any(char.IsControl))throw new DocForgeException("DOC_RST_LABEL","Code names must be visible text.");string anchor="code-"+MarkdownFrontend.Slug(codeName);Emit("<span id=\""+HtmlRenderer.Escape(anchor)+"\"></span>");Emit("");state.Symbols.Add(new("std","label",codeName,anchor,d.Options.GetValueOrDefault("caption")??codeName,new(d.Header.Path,d.Header.Line,1)));}
   Emit(fence + language); lines.AddRange(IncludedText.Dedent(d.Body,d.Options)); Emit(fence); Emit("");
  }
  else if(d.Name=="rubric")
  {
   CheckOptions(d,[]);if(string.IsNullOrWhiteSpace(d.Argument))throw new DocForgeException("DOC_RST_RUBRIC","rubric requires a title.");
   Emit("<p class=\"rubric\"><strong>"+HtmlRenderer.Escape(d.Argument)+"</strong></p>");Emit("");
  }
  else if(d.Name=="versionadded")
  {
   CheckOptions(d,[]);if(string.IsNullOrWhiteSpace(d.Argument))throw new DocForgeException("DOC_RST_VERSION","versionadded requires a version.");
   Emit("<aside class=\"versionadded\" role=\"note\"><p>Added in version "+HtmlRenderer.Escape(d.Argument)+"</p>");Emit("");
   var converted=ReStructuredTextFrontend.Convert(source with{Lines=d.Body},diagnostics,state.Config,state.Depth+1,state.Document);lines.AddRange(converted.Lines);state.Symbols.AddRange(converted.Symbols);Emit("");Emit("</aside>");Emit("");
  }
  else if(d.Name=="versionchanged")
  {
   CheckOptions(d,[]);if(string.IsNullOrWhiteSpace(d.Argument))throw new DocForgeException("DOC_RST_VERSION","versionchanged requires a version.");
   Emit("<aside class=\"versionchanged\" role=\"note\"><p>Changed in version "+HtmlRenderer.Escape(d.Argument)+"</p>");Emit("");
   var converted=ReStructuredTextFrontend.Convert(source with{Lines=d.Body},diagnostics,state.Config,state.Depth+1,state.Document);lines.AddRange(converted.Lines);state.Symbols.AddRange(converted.Symbols);Emit("");Emit("</aside>");Emit("");
  }
  else if(d.Name=="deprecated")
  {
   CheckOptions(d,[]);if(string.IsNullOrWhiteSpace(d.Argument))throw new DocForgeException("DOC_RST_VERSION","deprecated requires a version.");
   Emit("<aside class=\"deprecated\" role=\"note\"><p>Deprecated since version "+HtmlRenderer.Escape(d.Argument)+"</p>");Emit("");
   var converted=ReStructuredTextFrontend.Convert(source with{Lines=d.Body},diagnostics,state.Config,state.Depth+1,state.Document);lines.AddRange(converted.Lines);state.Symbols.AddRange(converted.Symbols);Emit("");Emit("</aside>");Emit("");
  }
  else if(d.Name=="compound")
  {
   CheckOptions(d,[]);if(d.Argument.Length>0)throw new DocForgeException("DOC_RST_ARGUMENT","compound takes no argument.");
   var converted=ReStructuredTextFrontend.Convert(source with{Lines=d.Body},diagnostics,state.Config,state.Depth+1,state.Document);lines.AddRange(converted.Lines);state.Symbols.AddRange(converted.Symbols);state.Navigation.AddRange(converted.Navigation);Emit("");
  }
  else if(d.Name=="container")
  {
   CheckOptions(d,[]);if(!Regex.IsMatch(d.Argument,@"^[a-zA-Z_][\w-]*(?:\s+[a-zA-Z_][\w-]*)*$"))throw new DocForgeException("DOC_RST_CLASS","container requires safe CSS class names.");
   Emit("<div class=\""+HtmlRenderer.Escape(d.Argument)+"\">");Emit("");
   var converted=ReStructuredTextFrontend.Convert(source with{Lines=d.Body},diagnostics,state.Config,state.Depth+1,state.Document);lines.AddRange(converted.Lines);state.Symbols.AddRange(converted.Symbols);Emit("");Emit("</div>");Emit("");
  }
  else if(d.Name=="confval")
  {
   CheckOptions(d,[]);string name=d.Argument.Trim();if(!Regex.IsMatch(name,@"^[\w.-]+$"))throw new DocForgeException("DOC_CONFVAL_NAME","confval requires one static configuration name.");
   string anchor="confval-"+MarkdownFrontend.Slug(name);Emit("### "+new string((char)96,1)+name+new string((char)96,1)+" {#"+anchor+"}");Emit("");
   state.Symbols.Add(new("std","confval",name,anchor,name,new(d.Header.Path,d.Header.Line,1)));
   var converted=ReStructuredTextFrontend.Convert(source with{Lines=d.Body},diagnostics,state.Config,state.Depth+1,state.Document);lines.AddRange(converted.Lines);state.Symbols.AddRange(converted.Symbols);Emit("");
  }
  else if (d.Name == "only")
  {
   CheckOptions(d, []);
   if (TagExpression.Evaluate(d.Argument, state.Config.Tags)) { var converted = ReStructuredTextFrontend.Convert(source with { Lines = d.Body }, diagnostics, state.Config, state.Depth + 1, state.Document); lines.AddRange(converted.Lines); state.Symbols.AddRange(converted.Symbols); state.Navigation.AddRange(converted.Navigation); }
  }
  else if (d.Name == "glossary")
  {
   CheckOptions(d, ["sorted"]); var groups = new List<(List<MappedLine> Terms, List<MappedLine> Definition)>();
   foreach (var line in d.Body) {
    if (line.Text.Trim().Length > 0 && !char.IsWhiteSpace(line.Text[0])) {
     if(groups.Count==0||groups[^1].Definition.Any(l=>!string.IsNullOrWhiteSpace(l.Text)))groups.Add(([line],[]));
     else groups[^1].Terms.Add(line);
    }else if (groups.Count > 0) groups[^1].Definition.Add(line);
   }
   var registered=new Dictionary<string,SourcePosition>(StringComparer.Ordinal);
   Emit("<dl class=\"glossary\">");
   foreach (var group in (d.Options.ContainsKey("sorted") ? groups.OrderBy(g => g.Terms[0].Text, StringComparer.Ordinal) : groups.AsEnumerable())) {
    foreach(var term in group.Terms){
     string name=term.Text.Trim().Normalize(),id="term-"+MarkdownFrontend.Slug(name);var position=new SourcePosition(term.Path,term.Line,1);
     if(registered.TryGetValue(name,out var previous)){diagnostics.Add(new("DOC_GLOSSARY_DUPLICATE",$"Duplicate glossary alias: {name}",Source:position,Related:[previous]));continue;}
     registered[name]=position;state.Symbols.Add(new("std","term",name,id,name,position));
     Emit("<dt id=\""+HtmlRenderer.Escape(id)+"\">"+HtmlRenderer.Escape(name)+"</dt>");
    }
    Emit("<dd>");Emit("");
    int indent = group.Definition.Where(l => l.Text.Trim().Length > 0).Select(l => l.Text.Length - l.Text.TrimStart().Length).DefaultIfEmpty(0).Min();
    var body = group.Definition.Select(l => l with { Text = l.Text.Length >= indent ? l.Text[indent..] : "", ColumnOffset = l.ColumnOffset + indent }).ToArray();
    var converted = ReStructuredTextFrontend.Convert(source with { Lines = body }, diagnostics, state.Config, state.Depth + 1, state.Document); lines.AddRange(converted.Lines); state.Symbols.AddRange(converted.Symbols); Emit(""); Emit("</dd>");
   }
   Emit("</dl>"); Emit("");
  }
  else if (d.Name == "index")
  {
   CheckOptions(d, []); foreach (var entry in new[] { d.Header with { Text = d.Argument } }.Concat(d.Body).Where(l => l.Text.Trim().Length > 0)) {
    foreach(string name in IndexTerms.Expand(entry.Text)){
     string id="index-"+RenderCache.HashText(entry.Path+":"+entry.Line+":"+name)[..16];
     state.Symbols.Add(new("std","index",name,id,name,new(entry.Path,entry.Line,1)));Emit("<span id=\""+id+"\"></span>");
    }
   }
   Emit("");
  }
  else if (d.Name == "toctree")
  {
   CheckOptions(d, ["maxdepth", "caption", "hidden", "titlesonly"]);
   if (d.Options.TryGetValue("maxdepth", out var value)) { if (!int.TryParse(value, out int limit) || limit is 0 or > 6 or < -1) throw new DocForgeException("DOC_NAV_DEPTH", "Native toctree maxdepth supports 1..6 or -1."); state.NavigationDepth = limit == -1 ? 6 : limit; }
   if (d.Options.ContainsKey("titlesonly")) state.NavigationDepth = 1;
   bool hidden = d.Options.ContainsKey("hidden");
   if (!hidden && d.Options.TryGetValue("caption", out var caption)) { Emit("**" + caption.Replace("*", "\\*") + "**"); Emit(""); }
   foreach (var entry in d.Body.Where(l => l.Text.Trim().Length > 0))
   {
    string name = entry.Text.Trim(), title = name; var named = Regex.Match(name, @"^(.*?)\s*<([^<>]+)>$"); bool explicitTitle = named.Success;
    if (explicitTitle) { title = named.Groups[1].Value.Trim(); name = named.Groups[2].Value; }
    if (Uri.TryCreate(name, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https") { if (!hidden) Emit("- [" + Label(title) + "](" + name + ")"); continue; }
    string relative = name.StartsWith('/') ? name.TrimStart('/') : PathRules.Portable(Path.Combine(Path.GetDirectoryName(source.RelativePath) ?? "", name));
    var parts = new List<string>(); foreach (string part in relative.Split('/')) { if (part == ".") continue; if (part == "..") { if (parts.Count == 0) throw new DocForgeException("DOC_TOCTREE_PATH", "Toctree target leaves the docset."); parts.RemoveAt(parts.Count - 1); } else parts.Add(part); }
    relative = string.Join("/", parts); if (Path.GetExtension(relative).Length == 0) relative += ".rst";
    state.Navigation.Add(new(relative, explicitTitle ? title : null));
    if (!hidden) Emit("- [" + Label(title) + "](xref:std:" + (explicitTitle ? "doc" : "doc-title") + ":" + Uri.EscapeDataString(relative) + ")");
   }
   Emit("");
  }
  else if (d.Name == "figure")
  {
   CheckOptions(d, ["alt","align"]); string id = label ?? "figure-" + RenderCache.HashText(d.Header.Path + ":" + d.Header.Line)[..16]; int number = ++state.FigureNumber;
   Emit("<figure id=\"" + HtmlRenderer.Escape(id) + "\">"); Emit("");
   Emit("![" + Label(d.Options.GetValueOrDefault("alt") ?? "") + "](" + d.Argument.Replace(" ", "%20") + ")"+RstImageAlignment.Attributes(d.Options)); Emit("");
   Emit("<figcaption>Figure " + number + "</figcaption>"); Emit("");
   var converted = ReStructuredTextFrontend.Convert(source with { Lines = d.Body }, diagnostics, state.Config, state.Depth + 1, state.Document); lines.AddRange(converted.Lines); state.Symbols.AddRange(converted.Symbols); Emit(""); Emit("</figure>"); Emit("");
   state.Symbols.Add(new("std", "figure", id, id, "Figure " + number, new(d.Header.Path, d.Header.Line, 1)));
   state.Symbols.Add(new("std", "label", id, id, "Figure " + number, new(d.Header.Path, d.Header.Line, 1)));
  }
  else if (d.Name == "math")
  {
   CheckOptions(d, ["label"]); string? id = d.Options.GetValueOrDefault("label") ?? label;
   string formula = string.Join("\n", new[] { d.Argument }.Concat(d.Body.Select(l => l.Text))).Trim();
   Emit("<div class=\"math\" role=\"math\"" + (id is null ? "" : " id=\"" + HtmlRenderer.Escape(id) + "\"") + "><pre><code>" + HtmlRenderer.Escape(formula) + "</code></pre></div>"); Emit("");
   if (id is not null) state.Symbols.Add(new("std", "label", id, id, formula, new(d.Header.Path, d.Header.Line, 1)));
  }
  else if (d.Name == "image")
  {
   CheckOptions(d, ["alt","align"]); string alt = d.Options.GetValueOrDefault("alt") ?? "";
   Emit("![" + Label(alt) + "](" + d.Argument.Replace(" ", "%20") + ")"+RstImageAlignment.Attributes(d.Options)); Emit("");
  }
  else if (RstDomains.Render(source, d, state, diagnostics, out var domain)) lines.AddRange(domain.Lines);
  else return false;
  rendered = new(source with { Lines = lines }, d.Next); return true;
 }
 public static void CheckOptions(RstDirective d, string[] allowed)
 {
  foreach (string option in d.Options.Keys) if (!allowed.Contains(option, StringComparer.Ordinal)) throw new DocForgeException("DOC_RST_OPTION_UNSUPPORTED", $"Unsupported {d.Name} option: {option}", new(d.Header.Path, d.Header.Line, 1));
 }
 public static string Label(string text) => text.Replace("[", "\\[").Replace("]", "\\]");
}
