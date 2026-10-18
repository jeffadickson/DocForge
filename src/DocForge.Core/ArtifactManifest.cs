using System.Text.Json;
namespace DocForge;
public sealed record ArtifactRecord(string Path, string Sha256);
public static class ArtifactManifest
{
 public static async Task WriteAsync(string output, CancellationToken token)
 {
  string target = Path.Combine(output, "_docforge", "manifest.json");
  var records = Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories)
   .Where(p => !string.Equals(p, target, PathRules.Comparison))
   .Select(p => new ArtifactRecord(PathRules.Portable(Path.GetRelativePath(output, p)), RenderCache.Hash(File.ReadAllBytes(p))))
   .OrderBy(r => r.Path, StringComparer.Ordinal).ToArray();
  await File.WriteAllTextAsync(target, JsonSerializer.Serialize(new { schemaVersion = 1, engine = EngineVersion.Value, artifacts = records }, ConfigurationJson.Options), token);
 }
}
