namespace DocForge;
public static class ComponentSources
{
 public static string Digest(string root,IEnumerable<KeyValuePair<string,byte[]>> files)=>RenderCache.HashText(string.Join("\n",files.Where(f=>PathRules.Contains(root,f.Key)).OrderBy(f=>PathRules.Portable(Path.GetRelativePath(root,f.Key)),StringComparer.Ordinal).Select(f=>PathRules.Portable(Path.GetRelativePath(root,f.Key))+":"+RenderCache.Hash(f.Value))));
 public static IReadOnlyList<DocPage> Parse(ResolvedBuild build,InputSnapshot snapshot,DiagnosticBag diagnostics)
 {
  var result=new List<DocPage>();
  foreach(var component in build.Config.Components) {
   string root=Root(build,component);
   var context=build with { SourceRoot=root, Document=build.Document with { Config=build.Config with {Project=component.Project,Version=component.Version,Locale=component.Locale} } };
   foreach(string file in snapshot.Files.Keys.Where(p=>PathRules.Contains(root,p) && (p.EndsWith(".md",StringComparison.OrdinalIgnoreCase) || p.EndsWith(".rst",StringComparison.OrdinalIgnoreCase))).Order(StringComparer.Ordinal)) {
    string relative=component.Prefix+"/"+PathRules.Portable(Path.GetRelativePath(root,file));
    var page=file.EndsWith(".rst",StringComparison.OrdinalIgnoreCase)?ReStructuredTextFrontend.Parse(NativeSourceReader.Read(context,snapshot,file) with { RelativePath=relative,DocsetPrefix=component.Prefix },diagnostics,context.Config):MarkdownFrontend.Parse(relative,file,snapshot.ReadText(file),diagnostics);
    page.Scope=new(component.Project,component.Version,component.Locale,root,component.Prefix); page.Route=UrlPaths.RouteFor(relative); result.Add(page);
   }
  }
  return result;
 }
 public static string Root(ResolvedBuild build,ComponentInput component)=>PathRules.Canonical(Path.GetFullPath(component.Root,build.Directory));
}
