namespace DocForge;
public static class PathRules
{
 public static StringComparison Comparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
 public static bool Contains(string root, string path)
 {
  string relative = Path.GetRelativePath(Path.GetFullPath(root), Path.GetFullPath(path));
  return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
 }
 public static void ValidateRoots(ResolvedBuild build)
 {
  string[] roots = [build.SourceRoot, build.OutputRoot, build.CacheRoot];
  for (int i = 0; i < roots.Length; i++)
   for (int j = i + 1; j < roots.Length; j++)
    if (Contains(roots[i], roots[j]) || Contains(roots[j], roots[i])) throw new DocForgeException("DOC_PATH_OVERLAP", "Source, output, and cache roots must not overlap.");
  string prefix = build.Config.BasePath;
  if (prefix is null || !prefix.StartsWith('/') || !prefix.EndsWith('/') || prefix.Contains('?') || prefix.Contains('#') || prefix.Contains('\\') || prefix.Split('/').Any(s => s is "." or "..") || prefix.Contains("//", StringComparison.Ordinal))
   throw new DocForgeException("DOC_CONFIG_BASEPATH", "basePath must be a URL path beginning and ending with /, without traversal or query components.");
 }
 public static string Confined(string root, string relative)
 {
  if (Path.IsPathRooted(relative)) throw new DocForgeException("DOC_PATH_ABSOLUTE", $"Expected a relative path: {relative}");
  string full = Path.GetFullPath(relative, root);
  if (!Contains(root, full)) throw new DocForgeException("DOC_PATH_ESCAPE", $"Path leaves its allowed root: {relative}");
  return full;
 }
 public static string Portable(string path) => path.Replace('\\', '/');
}
