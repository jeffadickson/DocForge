using System.Text;
namespace DocForge;
public sealed class InputSnapshot
{
 private readonly Dictionary<string, byte[]> files;
 private readonly string directory;
 public IReadOnlyDictionary<string, byte[]> Files => files;
 private InputSnapshot(Dictionary<string, byte[]> files, string directory) { this.files = files; this.directory = directory; }
 public byte[] ReadBytes(string path) => files.TryGetValue(path, out var bytes) ? bytes : throw new DocForgeException("DOC_INPUT_UNCAPTURED", $"Input was not captured: {path}");
 public string ReadText(string path) {
  try { return new UTF8Encoding(false,true).GetString(ReadBytes(path)).TrimStart('\uFEFF'); }
  catch(DecoderFallbackException) { throw new DocForgeException("DOC_INPUT_ENCODING",$"Expected valid UTF-8 input: {PathRules.Portable(Path.GetRelativePath(directory,path))}"); }
 }
 public static InputSnapshot Capture(ResolvedBuild build,CancellationToken token=default)
 {
  token.ThrowIfCancellationRequested();
  var captured=new Dictionary<string,byte[]>(PathRules.Comparison==StringComparison.OrdinalIgnoreCase?StringComparer.OrdinalIgnoreCase:StringComparer.Ordinal);
  long totalBytes=0;
  byte[] CaptureFile(string path) {
   token.ThrowIfCancellationRequested();
   if(captured.TryGetValue(path,out var existing))return existing;
   if(captured.Count>=10000)throw new DocForgeException("DOC_INPUT_LIMIT","Native snapshot exceeds 10,000 files.");
   long length=new FileInfo(path).Length;
   if(length>64L*1024*1024 || totalBytes+length>256L*1024*1024)throw new DocForgeException("DOC_INPUT_LIMIT","Native snapshot exceeds the 64 MiB file or 256 MiB generation budget.");
   using var input=File.OpenRead(path);using var output=new MemoryStream();byte[] chunk=new byte[8192];int read;
   while((read=input.Read(chunk))>0){token.ThrowIfCancellationRequested();if(output.Length+read>64L*1024*1024 || totalBytes+output.Length+read>256L*1024*1024)throw new DocForgeException("DOC_INPUT_LIMIT","Input grew past the snapshot byte budget.");output.Write(chunk,0,read);}
   byte[] bytes=output.ToArray();totalBytes+=bytes.LongLength;captured[path]=bytes;return bytes;
  }
  var files = new Dictionary<string, byte[]>(PathRules.Comparison == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
  foreach (string file in PathRules.SourceFiles(build.SourceRoot).Order(StringComparer.Ordinal)) files.Add(file, CaptureFile(file));
  if (build.Config.Theme is { } theme)
  {
   if (string.IsNullOrWhiteSpace(theme.Path)) throw new DocForgeException("DOC_THEME_PATH", "Theme path is required.");
   string themeRoot = PathRules.Canonical(Path.GetFullPath(theme.Path, build.Directory));
   if (PathRules.Contains(build.OutputRoot, themeRoot) || PathRules.Contains(themeRoot, build.OutputRoot) || PathRules.Contains(build.CacheRoot, themeRoot) || PathRules.Contains(themeRoot, build.CacheRoot)) throw new DocForgeException("DOC_THEME_OVERLAP", "Theme root must not overlap output or cache.");
   foreach (string file in PathRules.SourceFiles(themeRoot)) files[file] = CaptureFile(file);
  }
  foreach (string allowed in build.Config.IncludeRoots) {
   string root = PathRules.Canonical(Path.GetFullPath(allowed, build.Directory));
   if (PathRules.Contains(root, build.OutputRoot) || PathRules.Contains(build.OutputRoot, root) || PathRules.Contains(root, build.CacheRoot) || PathRules.Contains(build.CacheRoot, root)) throw new DocForgeException("DOC_INCLUDE_OVERLAP", "Include roots must not overlap output or cache.");
   if(!Directory.Exists(root))throw new DocForgeException("DOC_INCLUDE_ROOT_MISSING",$"Declared include root does not exist: {allowed}");
   foreach (string file in PathRules.SourceFiles(root)) files[file] = CaptureFile(file);
  }
  foreach(var component in build.Config.Components) {
   string root=ComponentSources.Root(build,component);
   if(PathRules.Contains(root,build.OutputRoot) || PathRules.Contains(build.OutputRoot,root) || PathRules.Contains(root,build.CacheRoot) || PathRules.Contains(build.CacheRoot,root) || PathRules.Contains(root,build.SourceRoot) || PathRules.Contains(build.SourceRoot,root))throw new DocForgeException("DOC_COMPONENT_OVERLAP","Component roots must be distinct from source/output/cache.");
   if(!Directory.Exists(root))throw new DocForgeException("DOC_INPUT_MISSING",$"Missing pinned component: {component.Origin}@{component.Revision}");
   foreach(string file in PathRules.SourceFiles(root))files[file]=CaptureFile(file);
   if(!ComponentSources.Digest(root,files).Equals(component.Sha256,StringComparison.OrdinalIgnoreCase))throw new DocForgeException("DOC_INPUT_HASH",$"Component digest mismatch: {component.Origin}@{component.Revision}");
  }
  foreach(var plugin in build.Config.Plugins) foreach(string input in plugin.Inputs.Prepend(plugin.Assembly)) {
   string path=PathRules.Canonical(Path.GetFullPath(input,build.Directory));
   if(PathRules.Contains(build.OutputRoot,path) || PathRules.Contains(build.CacheRoot,path))throw new DocForgeException("DOC_PLUGIN_OVERLAP","Plugin inputs must be outside output/cache.");
   if(!File.Exists(path))throw new DocForgeException("DOC_PLUGIN_INPUT",$"Missing plugin input: {input}");
   files[path]=CaptureFile(path);
  }
  if (build.Config.Api is { } api) {
   foreach (string input in api.Sources.Concat(api.References).Concat(api.XmlIncludes).Concat(api.AssetsFiles)) {
    string path = PathRules.Canonical(Path.GetFullPath(input,build.Directory));
    if (PathRules.Contains(build.OutputRoot,path) || PathRules.Contains(build.CacheRoot,path)) throw new DocForgeException("DOC_API_OVERLAP","API inputs cannot be in output or cache.");
    if (!File.Exists(path)) throw new DocForgeException("DOC_API_INPUT",$"Missing API input: {input}");
    files[path] = CaptureFile(path);
   }
   foreach (string project in api.Projects) {
    string projPath = PathRules.Canonical(Path.GetFullPath(project, build.Directory));
    var discovered = ApiProjectResolver.Discover(project, build.Directory, build.OutputRoot, build.CacheRoot);
    files[projPath] = CaptureFile(projPath);
    foreach (string src in discovered.Sources) files[src] = CaptureFile(src);
    if (api.AutoReferences && discovered.AssetsFile is { Length: > 0 } assetsPath && File.Exists(assetsPath))
     files[assetsPath] = CaptureFile(assetsPath);
   }
  }
  if (build.Config.Requirements is { } reqs) {
   foreach (string source in reqs.Sources) {
    string path = PathRules.Canonical(Path.GetFullPath(source, build.Directory));
    if (PathRules.Contains(build.OutputRoot, path) || PathRules.Contains(build.CacheRoot, path)) throw new DocForgeException("DOC_REQ_OVERLAP", "Requirement inputs cannot be in output or cache.");
    if (!File.Exists(path)) throw new DocForgeException("DOC_REQ_INPUT", $"Missing requirement source: {source}");
    files[path] = CaptureFile(path);
   }
   if (reqs.ReqForgeBundle is { Length: > 0 } bundle) {
    string path = PathRules.Canonical(Path.GetFullPath(bundle, build.Directory));
    if (PathRules.Contains(build.OutputRoot, path) || PathRules.Contains(build.CacheRoot, path)) throw new DocForgeException("DOC_REQ_OVERLAP", "ReqForge bundle cannot be in output or cache.");
    if (!File.Exists(path)) throw new DocForgeException("DOC_REQ_INPUT", $"Missing ReqForge bundle: {bundle}");
    files[path] = CaptureFile(path);
   }
  }
  if (build.Config.Doxygen is { } doxy) {
   string root = PathRules.Canonical(Path.GetFullPath(doxy.XmlDirectory, build.Directory));
   if (PathRules.Contains(root, build.OutputRoot) || PathRules.Contains(build.OutputRoot, root) || PathRules.Contains(root, build.CacheRoot) || PathRules.Contains(build.CacheRoot, root))
    throw new DocForgeException("DOC_DOXYGEN_OVERLAP", "Doxygen XML directory must not overlap output or cache.");
   if (!Directory.Exists(root)) throw new DocForgeException("DOC_DOXYGEN_INPUT", $"Missing Doxygen XML directory: {doxy.XmlDirectory}");
   foreach (string file in PathRules.SourceFiles(root).Where(f => f.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)).Order(StringComparer.Ordinal))
    files[file] = CaptureFile(file);
  }
  if (build.Config.Rustdoc is { } rustdoc) {
   foreach (string file in rustdoc.Files) {
    string path = PathRules.Canonical(Path.GetFullPath(file, build.Directory));
    if (PathRules.Contains(build.OutputRoot, path) || PathRules.Contains(build.CacheRoot, path))
     throw new DocForgeException("DOC_RUSTDOC_OVERLAP", "Rustdoc JSON inputs cannot be in output or cache.");
    if (!File.Exists(path)) throw new DocForgeException("DOC_RUSTDOC_INPUT", $"Missing rustdoc JSON file: {file}");
    files[path] = CaptureFile(path);
   }
  }
  foreach (var inventory in build.Config.Inventories) {
   string path = PathRules.Canonical(Path.GetFullPath(inventory.Path,build.Directory));
   if (PathRules.Contains(build.OutputRoot,path) || PathRules.Contains(build.CacheRoot,path)) throw new DocForgeException("DOC_INVENTORY_OVERLAP","Inventory inputs cannot be in output or cache.");
   if (!File.Exists(path)) throw new DocForgeException("DOC_INPUT_MISSING",$"Missing pinned inventory: {inventory.Name}");
   byte[] bytes = CaptureFile(path);
   if (!RenderCache.Hash(bytes).Equals(inventory.Sha256,StringComparison.OrdinalIgnoreCase)) throw new DocForgeException("DOC_INPUT_HASH",$"Inventory hash mismatch: {inventory.Name}");
   files[path] = bytes;
  }
  files[build.Document.FilePath] = CaptureFile(build.Document.FilePath);
  if(files.Count>10000)throw new DocForgeException("DOC_INPUT_LIMIT","Native snapshot exceeds 10,000 files.");
  var snapshot = new InputSnapshot(files, build.Directory);
  if (build.Document.ContentHash.Length > 0 && RenderCache.HashText(snapshot.ReadText(build.Document.FilePath)) != build.Document.ContentHash) throw new DocForgeException("DOC_INPUT_CHANGED", "Configuration changed during the build. Retry with stable inputs.");
  return snapshot;
 }
 public string Digest() => RenderCache.HashText(string.Join("\n", files.OrderBy(f=>f.Key,StringComparer.Ordinal).Select(f=>PathRules.Portable(Path.GetRelativePath(directory,f.Key))+":"+RenderCache.Hash(f.Value))));
 public void Verify(ResolvedBuild build,CancellationToken token=default)
 {
  var current = Capture(build,token);
  if (files.Count != current.files.Count || files.Any(f => !current.files.TryGetValue(f.Key, out var bytes) || !f.Value.AsSpan().SequenceEqual(bytes)))
   throw new DocForgeException("DOC_INPUT_CHANGED", "Inputs changed during the build. The previous published site is preserved; retry the build.");
 }
}
