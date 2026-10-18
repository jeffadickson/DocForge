namespace DocForge;
public static class ComponentSources
{
 public static string Digest(string root,IEnumerable<KeyValuePair<string,byte[]>> files)=>RenderCache.HashText(string.Join("\n",files.Where(f=>PathRules.Contains(root,f.Key)).OrderBy(f=>PathRules.Portable(Path.GetRelativePath(root,f.Key)),StringComparer.Ordinal).Select(f=>PathRules.Portable(Path.GetRelativePath(root,f.Key))+":"+RenderCache.Hash(f.Value))));
 public static string Root(ResolvedBuild build,ComponentInput component)=>PathRules.Canonical(Path.GetFullPath(component.Root,build.Directory));
}
