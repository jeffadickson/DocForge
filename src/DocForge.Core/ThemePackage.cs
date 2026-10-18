using System.Text.Json;
using System.Text.RegularExpressions;
namespace DocForge;
public sealed record ThemeManifest(int SchemaVersion, int EngineContract, string Template = "page.html", string Stylesheet = "style.css", IReadOnlyList<string>? Assets = null);
public sealed class ThemePackage(ThemeManifest manifest, string template, byte[] stylesheet, IReadOnlyDictionary<string, byte[]> assets, string fingerprint)
{
 public string Fingerprint { get; } = fingerprint;
 public static ThemePackage? Load(ResolvedBuild build, InputSnapshot snapshot)
 {
  if (build.Config.Theme is not { } theme) return null;
  string root = PathRules.Canonical(Path.GetFullPath(theme.Path, build.Directory));
  var manifest = JsonSerializer.Deserialize<ThemeManifest>(snapshot.ReadText(Path.Combine(root, "docforge-theme.json")), ConfigurationJson.Options) ?? throw new DocForgeException("DOC_THEME_MANIFEST", "Theme manifest is empty.");
  string template = snapshot.ReadText(PathRules.Confined(root, manifest.Template));
  byte[] style = snapshot.ReadBytes(PathRules.Confined(root, manifest.Stylesheet));
  var assets = new Dictionary<string, byte[]>(StringComparer.Ordinal);
  foreach (string path in manifest.Assets ?? []) assets.Add(path, snapshot.ReadBytes(PathRules.Confined(root, path)));
  string fingerprint = RenderCache.HashText(string.Join("\n", snapshot.Files.Where(f => PathRules.Contains(root, f.Key)).OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => Path.GetRelativePath(root, f.Key) + ":" + RenderCache.Hash(f.Value))));
  return new(manifest, template, style, assets, fingerprint);
 }
 public string Render(DocPage page, ResolvedBuild build, string content, NavigationContext? navigation)
 {
  var tokens = new Dictionary<string, string>(StringComparer.Ordinal) {
   ["title"]=HtmlRenderer.Escape(page.Title), ["content"]=content, ["locale"]=HtmlRenderer.Escape(build.Config.Locale), ["project"]=HtmlRenderer.Escape(build.Config.Project),
   ["navigation"]=NavigationBuilder.Render(page, build, navigation), ["search"]=SearchIndex.Form(build), ["readingOrder"]=NavigationBuilder.ReadingOrder(build, navigation),
   ["basePath"]=HtmlRenderer.Escape(build.Config.BasePath), ["stylesheet"]=UrlPaths.Site(build.Config.BasePath, "_docforge/style.css"), ["themeBasePath"]=UrlPaths.Site(build.Config.BasePath, "_docforge/theme") + "/"
  };
  return Regex.Replace(template, @"\{\{([a-zA-Z]+)\}\}", m => tokens.TryGetValue(m.Groups[1].Value, out var value) ? value : throw new DocForgeException("DOC_THEME_TOKEN", $"Unknown theme token: {m.Value}"));
 }
 public async Task WriteAsync(string destination, CancellationToken token)
 {
  await File.WriteAllBytesAsync(Path.Combine(destination, "_docforge", "style.css"), stylesheet, token);
  foreach (var asset in assets) {
   string path = PathRules.Confined(Path.Combine(destination, "_docforge", "theme"), asset.Key); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
   await File.WriteAllBytesAsync(path, asset.Value, token);
  }
 }
}
