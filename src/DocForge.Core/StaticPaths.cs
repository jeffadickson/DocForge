namespace DocForge;
public static class StaticPaths
{
 private static readonly IReadOnlyDictionary<string, string> Types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
  [".html"]="text/html; charset=utf-8", [".css"]="text/css; charset=utf-8", [".js"]="text/javascript; charset=utf-8", [".json"]="application/json; charset=utf-8",
  [".png"]="image/png", [".jpg"]="image/jpeg", [".jpeg"]="image/jpeg", [".svg"]="image/svg+xml", [".gif"]="image/gif", [".webp"]="image/webp", [".ico"]="image/x-icon",
  [".epub"]="application/epub+zip", [".xml"]="application/xml; charset=utf-8", [".xhtml"]="application/xhtml+xml; charset=utf-8",
  [".txt"]="text/plain; charset=utf-8", [".pdf"]="application/pdf", [".woff2"]="font/woff2"
 };
 public static string ContentType(string path) => Types.GetValueOrDefault(Path.GetExtension(path)) ?? "application/octet-stream";
 public static string? RequestFile(string rawPath, string basePath)
 {
  if(rawPath.Length>8192 || rawPath.Any(c=>c<32 || c==127) || System.Text.RegularExpressions.Regex.IsMatch(rawPath,@"%(?![0-9a-fA-F]{2})"))return null;
  if (!rawPath.StartsWith(basePath, StringComparison.Ordinal)) return null;
  string path = Uri.UnescapeDataString(rawPath[basePath.Length..]);
  if(path.StartsWith('/') || path.Contains("//",StringComparison.Ordinal))return null;
  if(path.Any(c=>c<32 || c==127) || path.Split('/').Any(p=>p.StartsWith('.')))return null;
  if (path.Contains('\\') || path.Split('/').Any(p => p is "." or "..")) return null;
  return path.Length == 0 || path.EndsWith('/') ? path + "index.html" : path;
 }
}
