using System.Text.RegularExpressions;
namespace DocForge;
public static class SourceDiscovery
{
 public static bool IsDocument(string file, ResolvedBuild build)
 {
  if (!PathRules.Contains(build.SourceRoot, file) || !(file.EndsWith(".md", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".rst", StringComparison.OrdinalIgnoreCase))) return false;
  if(build.Config.Theme is { } theme && PathRules.Contains(Path.GetFullPath(theme.Path,build.Directory),file))return false;
  string relative = PathRules.Portable(Path.GetRelativePath(build.SourceRoot, file));
  return !build.Config.Exclude.Any(pattern => Matches(relative, pattern));
 }
 public static bool Matches(string relative, string pattern)
 {
  string expression = Regex.Escape(PathRules.Portable(pattern)).Replace(@"\*\*/", "(?:.*/)?").Replace(@"\*\*", ".*").Replace(@"\*", "[^/]*").Replace(@"\?", "[^/]");
  return Regex.IsMatch(relative, "^" + expression + "$", RegexOptions.CultureInvariant);
 }
}
