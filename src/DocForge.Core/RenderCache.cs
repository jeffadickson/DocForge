using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace DocForge;
public sealed record CachedPage(string Fingerprint, string Hash);
public sealed record CacheManifest(int SchemaVersion, string Engine, Dictionary<string, CachedPage> Pages);
public sealed class RenderCache
{
 private readonly ResolvedBuild build;
 private readonly CacheManifest previous;
 private readonly Dictionary<string, CachedPage> next = new(StringComparer.Ordinal);
 private readonly string context;
 private RenderCache(ResolvedBuild build, CacheManifest previous)
 {
  this.build = build; this.previous = previous;
  context = typeof(BuildEngine).Module.ModuleVersionId.ToString() + JsonSerializer.Serialize(build.Config, ConfigurationJson.Options) + EngineVersion.Value + typeof(Markdig.Markdown).Assembly.GetName().Version + typeof(AngleSharp.Html.Parser.HtmlParser).Module.ModuleVersionId;
 }
 public static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
 public static string HashText(string text) => Hash(Encoding.UTF8.GetBytes(text));
 public static RenderCache Open(ResolvedBuild build)
 {
  var manifest = new CacheManifest(1, EngineVersion.Value, new(StringComparer.Ordinal));
  string path = Path.Combine(build.CacheRoot, "render-manifest.json");
  try
  {
   if (File.Exists(path) && new FileInfo(path).Length < 4 * 1024 * 1024) {
    var loaded = JsonSerializer.Deserialize<CacheManifest>(File.ReadAllText(path), ConfigurationJson.Options);
    if (loaded is { SchemaVersion: 1 } && loaded.Engine == EngineVersion.Value && loaded.Pages is not null) manifest = loaded;
   }
  }
  catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException) { }
  return new(build, manifest);
 }
 public string Fingerprint(DocPage page, IReadOnlyList<NavigationItem> navigation, string extra = "", InputSnapshot? snapshot = null)
 {
  var inputs = page.Dependencies.Order(StringComparer.Ordinal).Select(path => PathRules.Portable(Path.GetRelativePath(build.SourceRoot, path)) + ":" + Hash(snapshot is null ? File.ReadAllBytes(path) : snapshot.ReadBytes(path)));
  return HashText(context + extra + "\n" + string.Join("\n", inputs) + "\n" + string.Join("\n", navigation.Select(n => n.Page.Route + ":" + n.Title)));
 }
 public bool Reuse(DocPage page, string fingerprint, string target)
 {
  if (!previous.Pages.TryGetValue(page.Route, out var cached) || cached is null || cached.Fingerprint != fingerprint) return false;
  string old = PathRules.Confined(build.OutputRoot, page.Route);
  if (!File.Exists(old) || Hash(File.ReadAllBytes(old)) != cached.Hash) return false;
  File.Copy(old, target, true); return true;
 }
 public void Record(DocPage page, string fingerprint, string output) => next[page.Route] = new(fingerprint, Hash(File.ReadAllBytes(output)));
 public async Task SaveAsync(CancellationToken token)
 {
  Directory.CreateDirectory(build.CacheRoot);
  string path = Path.Combine(build.CacheRoot, "render-manifest.json"), temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
  try { await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(new CacheManifest(1, EngineVersion.Value, next), ConfigurationJson.Options), token); File.Move(temporary, path, true); }
  finally { if (File.Exists(temporary)) File.Delete(temporary); }
 }
}
