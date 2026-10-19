using System.Text.RegularExpressions;
namespace DocForge;
public sealed class RouteRegistry(DiagnosticBag diagnostics)
{
 private readonly Dictionary<string, string> routes = new(StringComparer.OrdinalIgnoreCase);
 public void Add(string route, string owner)
 {
  route = PathRules.Portable(route).Normalize();
  if (route.Split('/').Any(InvalidSegment)) { diagnostics.Add(new("DOC_ROUTE_INVALID", $"Output route is not portable: {route}")); return; }
  if (route == OutputTransaction.Marker || route.Equals("sitemap.xml",StringComparison.OrdinalIgnoreCase) || route.Equals("objects.inv",StringComparison.OrdinalIgnoreCase) || route.Equals("genindex.html", StringComparison.OrdinalIgnoreCase) || route.StartsWith("_docforge/", StringComparison.OrdinalIgnoreCase)) { diagnostics.Add(new("DOC_ROUTE_RESERVED", $"Output route is reserved: {route}")); return; }
  var prefix=routes.FirstOrDefault(p=>route.StartsWith(p.Key+"/",StringComparison.OrdinalIgnoreCase) || p.Key.StartsWith(route+"/",StringComparison.OrdinalIgnoreCase));
  if(prefix.Key is not null){diagnostics.Add(new("DOC_ROUTE_COLLISION",$"A route cannot be both a file and directory: {route} conflicts with {prefix.Key}."));return;}
  if (routes.TryGetValue(route, out var existing) && existing != owner) diagnostics.Add(new("DOC_ROUTE_COLLISION", $"Output route {route} collides between {existing} and {owner}."));
  else routes[route] = owner;
 }
 public static bool InvalidSegment(string value)
 {
  if (value.Length == 0 || value is "." or ".." || value.EndsWith(' ') || value.EndsWith('.')) return true;
  if (Regex.IsMatch(value, "[<>:\"\\\\|?*\\x00-\\x1f]")) return true;
  string name = value.Split('.')[0].ToUpperInvariant();
  return name is "CON" or "PRN" or "AUX" or "NUL" || Regex.IsMatch(name, "^(COM|LPT)[1-9¹²³]$");
 }
}
