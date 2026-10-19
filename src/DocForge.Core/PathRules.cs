namespace DocForge;
public static class PathRules
{
 public static StringComparison Comparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
 public static string Canonical(string path)
 {
  string full = Path.GetFullPath(path), current = Path.GetPathRoot(full)!;
  foreach (string part in full[current.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
  {
   current = Path.Combine(current, part);
   FileSystemInfo? info = Directory.Exists(current) ? new DirectoryInfo(current) : File.Exists(current) ? new FileInfo(current) : null;
   if (info?.LinkTarget is not null) current = info.ResolveLinkTarget(true)?.FullName ?? throw new DocForgeException("DOC_PATH_LINK", $"Unresolved filesystem link: {current}");
  }
  return Path.TrimEndingDirectorySeparator(current);
 }
 public static IEnumerable<string> SourceFiles(string root)
 {
  var stack = new Stack<string>(); var visited = new HashSet<string>(Comparison == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal); stack.Push(root);
  while (stack.TryPop(out string? directory))
  {
   if (!visited.Add(Canonical(directory))) throw new DocForgeException("DOC_PATH_CYCLE", $"Repeated or cyclic source directory: {directory}");
   foreach (string entry in Directory.EnumerateFileSystemEntries(directory).Order(StringComparer.Ordinal))
   {
    if (!Contains(root, entry)) throw new DocForgeException("DOC_PATH_ESCAPE", $"Source filesystem link leaves its root: {entry}");
    if (Directory.Exists(entry)) stack.Push(entry); else yield return entry;
   }
  }
 }
 public static bool Contains(string root, string path)
 {
  string relative = Path.GetRelativePath(Canonical(root), Canonical(path));
  return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
 }
 public static void ValidateRoots(ResolvedBuild build)
 {
  string[] roots = [build.SourceRoot, build.OutputRoot, build.CacheRoot];
  for (int i = 0; i < roots.Length; i++)
   for (int j = i + 1; j < roots.Length; j++)
    if (Contains(roots[i], roots[j]) || Contains(roots[j], roots[i])) throw new DocForgeException("DOC_PATH_OVERLAP", "Source, output, and cache roots must not overlap.");
  if(Contains(build.OutputRoot,build.Document.FilePath) || Contains(build.CacheRoot,build.Document.FilePath))throw new DocForgeException("DOC_CONFIG_OVERLAP","Configuration must be outside generated output and cache.");
  string prefix = build.Config.BasePath;
  string decoded=prefix is null?"":Uri.UnescapeDataString(prefix);
  if(prefix?.IndexOfAny(['"','<','>',(char)39,(char)96])>=0)throw new DocForgeException("DOC_CONFIG_BASEPATH","basePath must URL-encode attribute delimiters.");
  if(decoded.Any(c=>c<=32 || c==127) || decoded.Contains('\\') || decoded.Split('/').Any(s=>s is "." or "..") || System.Text.RegularExpressions.Regex.IsMatch(prefix??"",@"%(?![a-fA-F0-9]{2})"))throw new DocForgeException("DOC_CONFIG_BASEPATH","basePath contains invalid encoded path characters.");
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
