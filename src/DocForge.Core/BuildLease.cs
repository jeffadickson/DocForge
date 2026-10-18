namespace DocForge;
public sealed class BuildLease : IDisposable
{
 private readonly List<FileStream> streams = [];
 private BuildLease() { }
 public static BuildLease Acquire(ResolvedBuild build)
 {
  var lease = new BuildLease();
  try
  {
   foreach (string path in new[] { build.OutputRoot + ".docforge.lock", build.CacheRoot + ".docforge.lock" }.Distinct(PathRules.Comparison == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal).Order(StringComparer.Ordinal))
   {
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    try { lease.streams.Add(new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)); }
    catch (IOException) { throw new DocForgeException("DOC_BUILD_BUSY", $"Another writer owns the output or cache lease: {path}", operational: true); }
   }
   return lease;
  }
  catch { lease.Dispose(); throw; }
 }
 public void Dispose() { foreach (var stream in streams.AsEnumerable().Reverse()) stream.Dispose(); streams.Clear(); }
}
