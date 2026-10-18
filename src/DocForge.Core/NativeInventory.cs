using System.Text.Json;
namespace DocForge;
public sealed record NativeSymbol(string Project, string Version, string Locale, string Domain, string Kind, string Name, string Title, string Url);
public static class NativeInventory
{
 public static async Task WriteAsync(SymbolIndex index, ResolvedBuild build, string destination, CancellationToken token)
 {
  var symbols = index.Entries.Where(e => e.Value.Count == 1).Select(e => new NativeSymbol(e.Key.Project, e.Key.Version, e.Key.Locale, e.Key.Domain, e.Key.Kind, e.Key.Name, e.Value[0].Title, UrlPaths.Site(build.Config.BasePath, e.Value[0].Page.Route, e.Value[0].Anchor)))
   .OrderBy(s => s.Domain, StringComparer.Ordinal).ThenBy(s => s.Kind, StringComparer.Ordinal).ThenBy(s => s.Name, StringComparer.Ordinal).ToArray();
  await File.WriteAllTextAsync(Path.Combine(destination,"_docforge","components.json"),JsonSerializer.Serialize(new {schemaVersion=1,components=build.Config.Components.Select(c=>new {c.Prefix,c.Origin,c.Revision,c.Sha256,c.Project,c.Version,c.Locale})},ConfigurationJson.Options),token);
  await File.WriteAllBytesAsync(Path.Combine(destination,"objects.inv"), SphinxInventory.Write(new(build.Config.Project,build.Config.Version,symbols.Select(s=>new InventoryObject(s.Name,s.Domain,s.Kind,s.Url,s.Title)).ToArray())),token);
  await File.WriteAllTextAsync(Path.Combine(destination, "_docforge", "symbols.json"), JsonSerializer.Serialize(new { schemaVersion = 1, symbols }, ConfigurationJson.Options), token);
 }
}
