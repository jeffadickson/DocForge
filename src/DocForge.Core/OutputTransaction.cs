using System.Text.Json;
namespace DocForge;
public sealed class OutputTransaction : IDisposable
{
 public const string Marker = ".docforge-output.json";
 private readonly string output;
 private readonly string backup;
 private bool published;
 public string StageRoot { get; }
 public OutputTransaction(string output)
 {
  this.output = Path.GetFullPath(output);
  PublicationRecovery.Recover(this.output);
  if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any() && !IsOwned(output))
   throw new DocForgeException("DOC_OUTPUT_UNMANAGED", "Refusing to replace a nonempty directory without a DocForge ownership marker.");
  StageRoot = this.output + ".docforge-stage-" + Guid.NewGuid().ToString("N");
  backup = this.output + ".docforge-backup-" + Guid.NewGuid().ToString("N");
  Directory.CreateDirectory(StageRoot);
  File.WriteAllText(Path.Combine(StageRoot, Marker), "{\"schemaVersion\":1,\"engine\":\"DocForge\"}\n");
 }
 public static bool IsOwned(string directory)
 {
  string marker=Path.Combine(directory,Marker);
  try {
   if(!File.Exists(marker) || new FileInfo(marker).Length>4096 || !PathRules.Contains(directory,marker))return false;
   using var json=JsonDocument.Parse(File.ReadAllText(marker)); var root=json.RootElement;
   if(root.ValueKind!=JsonValueKind.Object || root.EnumerateObject().Count()!=2 || root.EnumerateObject().Select(p=>p.Name).Distinct(StringComparer.Ordinal).Count()!=2)return false;
   return root.ValueKind==JsonValueKind.Object && root.TryGetProperty("schemaVersion",out var version) && version.TryGetInt32(out int number) && number==1 && root.TryGetProperty("engine",out var engine) && engine.ValueKind==JsonValueKind.String && engine.GetString()=="DocForge";
  } catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException) { return false; }
 }
 public void Publish(CancellationToken token)
 {
  token.ThrowIfCancellationRequested();
  if(!IsOwned(StageRoot) || !string.Equals(PathRules.Canonical(StageRoot),Path.GetFullPath(StageRoot),PathRules.Comparison))throw new DocForgeException("DOC_STAGE_OWNERSHIP","Staging ownership changed before publication.");
  bool hadOutput = Directory.Exists(output);
  if(hadOutput && Directory.EnumerateFileSystemEntries(output).Any() && !IsOwned(output))throw new DocForgeException("DOC_OUTPUT_UNMANAGED","Output ownership changed before publication.");
  if(hadOutput && !Directory.EnumerateFileSystemEntries(output).Any()){Directory.Delete(output);hadOutput=false;}
  PublicationRecovery.Prepare(new(1,output,StageRoot,backup,hadOutput));
  if (hadOutput) Directory.Move(output, backup);
  try { Directory.Move(StageRoot, output); published = true; }
  catch { if (hadOutput && !Directory.Exists(output)) Directory.Move(backup, output); throw; }
  if (hadOutput) { try { DeleteOwned(backup, ".docforge-backup-"); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
  if(!Directory.Exists(backup))File.Delete(PublicationRecovery.Journal(output));
 }
 private void DeleteOwned(string path, string suffix)
 {
  string expectedParent = Path.GetDirectoryName(output)!;
  if (!string.Equals(Path.GetDirectoryName(path), expectedParent, PathRules.Comparison) || !Path.GetFileName(path).StartsWith(Path.GetFileName(output) + suffix, StringComparison.Ordinal))
   throw new InvalidOperationException("Refusing cleanup outside the owned publication directory.");
  if (Directory.Exists(path)) {
   if (!string.Equals(PathRules.Canonical(path), Path.GetFullPath(path), PathRules.Comparison)) throw new IOException("Refusing cleanup of a replaced staging link.");
   if(!IsOwned(path))throw new IOException("Refusing cleanup without a valid ownership marker.");
   _=PathRules.SourceFiles(path).ToArray();
   Directory.Delete(path, true);
  }
 }
 public void Dispose() { if (!published) DeleteOwned(StageRoot, ".docforge-stage-"); }
}
