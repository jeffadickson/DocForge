namespace DocForge;
public static class UrlPaths
{
 public static string EncodeRoute(string route) => string.Join("/", PathRules.Portable(route).Split('/').Select(Uri.EscapeDataString));
 public static string Site(string prefix, string route, string? anchor = null) => prefix + EncodeRoute(route) + (string.IsNullOrEmpty(anchor) ? "" : "#" + Uri.EscapeDataString(anchor));
 public static string RouteFor(string source) => PathRules.Portable(Path.ChangeExtension(source, ".html"));
}
