namespace DocForge;
public static class ApiPages
{
 /// <summary>Generates the semantic Markdown API reference page from Roslyn-extracted .NET symbols.</summary>
 /// <satisfies id="DOC-099@v1" />
 public static DocPage? Create(ResolvedBuild build,InputSnapshot snapshot,DiagnosticBag diagnostics,CancellationToken token,IReadOnlyDictionary<string,RequirementAuditItem>? requirements=null,IReadOnlyList<ApiMember>? preExtracted=null)
 {
  if (build.Config.Api is not { } options) return null;
  string relative=PathRules.Portable(options.Output);
  if (!relative.EndsWith(".md",StringComparison.Ordinal) || relative.StartsWith('_')) throw new DocForgeException("DOC_API_OUTPUT","API output must be a portable Markdown page path outside reserved routes.");
  _=PathRules.Confined(build.SourceRoot,relative);
  var members=preExtracted ?? ApiExtractor.Extract(build,snapshot,diagnostics,token); var text=new System.Text.StringBuilder("# API reference\n\n");
  foreach(var m in members) {
   string anchor="api-"+RenderCache.HashText(m.Id)[..24];
   text.AppendLine("## "+Escape(m.Name)+" {#"+anchor+"}").AppendLine().AppendLine("~~~csharp").AppendLine(m.Signature).AppendLine("~~~").AppendLine().AppendLine(ApiDocumentation.Render(m,diagnostics)).AppendLine();
   if(m.Deprecation is { } deprecated)text.AppendLine("> **Deprecated:** "+Escape(deprecated.Message)+(deprecated.IsError?" (compile-time error)":"")).AppendLine();
   if(options.SourceBaseUrl is { Length: > 0 } srcBase){string trimmed=srcBase.TrimEnd('/');text.AppendLine($"[View Source]({trimmed}/{Uri.EscapeDataString(m.Source.Path).Replace("%2F","/")}#L{m.Source.Line})").AppendLine();}
   foreach(var trace in ApiDocumentation.RequirementTraces(m.Xml)){
    if(requirements is not null && requirements.TryGetValue(trace.Id,out var reqItem)){
     text.AppendLine($"<span class=\"req-tier {RequirementEngine.TierCssClass(reqItem.Tier)}\">{reqItem.Tier}</span> [Requirement {Escape(trace.Id)}](xref:req:item:{Uri.EscapeDataString(trace.Id)})").AppendLine();
    } else if(options.ReferenceLinks.TryGetValue(trace.Id,out var reqTarget) || options.ReferenceLinks.TryGetValue("req:item:"+trace.Id,out reqTarget)){
     text.AppendLine($"[Requirement {Escape(trace.Id)}]({reqTarget})").AppendLine();
    }
   }
   foreach(var link in ApiDocumentation.ExternalReferences(m.Xml,diagnostics,m.Source))text.AppendLine("["+Escape(link.Title)+"]("+link.Url+")").AppendLine();
   var explicitReferences=ApiDocumentation.References(m.Xml).ToHashSet(StringComparer.Ordinal);
   foreach(string reference in ApiDocumentation.References(m.Xml,true)){if(!explicitReferences.Contains(reference) && !members.Any(member=>member.Id==reference) && !options.ReferenceLinks.ContainsKey(reference))continue;string target=options.ReferenceLinks.TryGetValue(reference,out var remote) && !members.Any(member=>member.Id==reference)?remote:"xref:dotnet:member:"+Uri.EscapeDataString(reference);text.AppendLine("[Related symbol]("+target+")").AppendLine();}
  }
  var page=MarkdownFrontend.Parse(relative,Path.Combine(build.SourceRoot,relative),text.ToString(),diagnostics); page.Route=UrlPaths.RouteFor(relative);page.ApiMembers=members; page.Dependencies.Clear();
  foreach(string input in options.Sources.Concat(options.References).Concat(options.XmlIncludes).Concat(options.AssetsFiles)) page.Dependencies.Add(PathRules.Canonical(Path.GetFullPath(input,build.Directory)));
  foreach(string project in options.Projects){
   page.Dependencies.Add(PathRules.Canonical(Path.GetFullPath(project,build.Directory)));
   var discovered = ApiProjectResolver.Discover(project,build.Directory,build.OutputRoot,build.CacheRoot);
   foreach(string src in discovered.Sources) page.Dependencies.Add(src);
   if(options.AutoReferences && discovered.AssetsFile is { Length: > 0 } ap) page.Dependencies.Add(ap);
  }
  foreach(var m in members) {
   string anchor="api-"+RenderCache.HashText(m.Id)[..24]; page.LocalSymbols.Add(new("dotnet","member",m.Id,anchor,m.Name,m.Source));
   if(m.Id.StartsWith("M:")){int parameters=m.Id.IndexOf('(');page.LocalSymbols.Add(new("dotnet","overload",parameters<0?m.Id:m.Id[..parameters],anchor,m.Name,m.Source,true));}
  }
  return page;
 }
 private static string Escape(string value)=>value.Replace("\\","\\\\").Replace("*","\\*").Replace("_","\\_").Replace("<","&lt;").Replace(">","&gt;").Replace("[","\\[").Replace("]","\\]");
}
