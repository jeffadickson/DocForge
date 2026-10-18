using System.Text;
namespace DocForge;
public sealed class InputSnapshot
{
 private readonly Dictionary<string, byte[]> files;
 public IReadOnlyDictionary<string, byte[]> Files => files;
 private InputSnapshot(Dictionary<string, byte[]> files) => this.files = files;
 public byte[] ReadBytes(string path) => files.TryGetValue(path, out var bytes) ? bytes : throw new DocForgeException("DOC_INPUT_UNCAPTURED", $"Input was not captured: {path}");
 public string ReadText(string path) => Encoding.UTF8.GetString(ReadBytes(path)).TrimStart('\uFEFF');
 public static InputSnapshot Capture(ResolvedBuild build)
 {
  var files = new Dictionary<string, byte[]>(PathRules.Comparison == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
  foreach (string file in Directory.EnumerateFiles(build.SourceRoot, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)) files.Add(file, File.ReadAllBytes(file));
  files[build.Document.FilePath] = File.ReadAllBytes(build.Document.FilePath);
  var snapshot = new InputSnapshot(files);
  if (build.Document.ContentHash.Length > 0 && RenderCache.HashText(snapshot.ReadText(build.Document.FilePath)) != build.Document.ContentHash) throw new DocForgeException("DOC_INPUT_CHANGED", "Configuration changed during the build. Retry with stable inputs.");
  return snapshot;
 }
 public void Verify(ResolvedBuild build)
 {
  var current = Capture(build);
  if (files.Count != current.files.Count || files.Any(f => !current.files.TryGetValue(f.Key, out var bytes) || !f.Value.AsSpan().SequenceEqual(bytes)))
   throw new DocForgeException("DOC_INPUT_CHANGED", "Inputs changed during the build. The previous published site is preserved; retry the build.");
 }
}
