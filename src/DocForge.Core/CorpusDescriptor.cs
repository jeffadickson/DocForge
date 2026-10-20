using System.Text.Json;
using System.Text.Json.Serialization;
namespace DocForge;
public sealed record CorpusDescriptor
{
 [JsonRequired] public int SchemaVersion { get; init; }
 [JsonRequired] public string Kind { get; init; } = "";
 [JsonRequired] public string SourceRevision { get; init; } = "";
 [JsonRequired] public string LicenseFile { get; init; } = "";
 [JsonRequired] public IReadOnlyDictionary<string,string> FileHashes { get; init; } = new Dictionary<string,string>();
 public string? Origin {get;init;}
 public string? CorpusRoot {get;init;}
 public string ConfigurationFile {get;init;}="conf.py";
 public IReadOnlyList<string> ExtensionSources { get; init; } = [];
 public IReadOnlyList<string> IncludedSources { get; init; } = [];
}
public static class CorpusProvenance
{
 public static async Task<CorpusDescriptor> VerifyAsync(ResolvedBuild build,string descriptor,bool requireReal,CancellationToken token)
 {
  CorpusDescriptor corpus;
  try { corpus=JsonSerializer.Deserialize<CorpusDescriptor>(await File.ReadAllTextAsync(descriptor,token),ConfigurationJson.Options) ?? throw new JsonException("Empty corpus descriptor."); }
  catch(JsonException error) { throw new DocForgeException("DOC_CORPUS_SCHEMA",error.Message); }
  if(corpus.SchemaVersion!=1 || string.IsNullOrWhiteSpace(corpus.SourceRevision) || corpus.FileHashes is null || corpus.ExtensionSources is null || corpus.IncludedSources is null || corpus.FileHashes.Count==0)throw new DocForgeException("DOC_CORPUS_SCHEMA","Corpus needs schema 1, a pinned revision and source hashes.");
  string root=string.IsNullOrWhiteSpace(corpus.CorpusRoot)?build.SourceRoot:PathRules.Confined(build.Directory,corpus.CorpusRoot);
  if(string.IsNullOrWhiteSpace(corpus.ConfigurationFile))throw new DocForgeException("DOC_CORPUS_SCOPE","Corpus configuration path is required.");
  if(string.IsNullOrWhiteSpace(corpus.LicenseFile) || !corpus.FileHashes.ContainsKey(corpus.LicenseFile) || !corpus.FileHashes.ContainsKey(corpus.ConfigurationFile))throw new DocForgeException("DOC_CORPUS_SCOPE","License and executable configuration must be pinned in the corpus hashes.");
  if(corpus.Kind is not ("real-manual" or "synthetic"))throw new DocForgeException("DOC_CORPUS_SCHEMA","Corpus kind must explicitly be real-manual or synthetic.");
  if(requireReal && corpus.Kind!="real-manual")throw new DocForgeException("DOC_CORPUS_SYNTHETIC","A synthetic fixture cannot satisfy the real-manual acceptance gate.");
  foreach(var file in corpus.FileHashes)if(string.IsNullOrWhiteSpace(file.Key)||file.Key.Contains('\\')||Path.IsPathRooted(file.Key)||file.Key.Split('/').Any(p=>p is "" or "." or "..")||file.Value is null||file.Value.Length!=64||!file.Value.All(Uri.IsHexDigit))throw new DocForgeException("DOC_CORPUS_SCHEMA","Corpus paths must be portable relative files with SHA-256 hashes.");
  if(requireReal&&(corpus.SourceRevision.Length!=40||!corpus.SourceRevision.All(Uri.IsHexDigit)))throw new DocForgeException("DOC_CORPUS_REVISION","Real manuals require a full 40-character Git revision.");
  if(requireReal&&(!Uri.TryCreate(corpus.Origin,UriKind.Absolute,out var origin)||origin.Scheme!="https"||origin.UserInfo.Length>0))throw new DocForgeException("DOC_CORPUS_ORIGIN","Real manuals require an HTTPS source origin without credentials.");
  if(!File.Exists(PathRules.Confined(root,corpus.LicenseFile)))throw new DocForgeException("DOC_CORPUS_LICENSE","Corpus license provenance file is missing.");
  foreach(var file in corpus.FileHashes) {
   token.ThrowIfCancellationRequested();
   string path=PathRules.Confined(root,file.Key);
   if(PathRules.Contains(build.OutputRoot,path)||PathRules.Contains(build.CacheRoot,path))throw new DocForgeException("DOC_CORPUS_SCOPE","Corpus inputs cannot come from generated output or cache.");
   if(File.Exists(path)&&new FileInfo(path).Length>64L*1024*1024)throw new DocForgeException("DOC_CORPUS_LIMIT","Corpus file exceeds 64 MiB.");
   if(!File.Exists(path) || !RenderCache.Hash(await File.ReadAllBytesAsync(path,token)).Equals(file.Value,StringComparison.OrdinalIgnoreCase))throw new DocForgeException("DOC_CORPUS_HASH",$"Corpus source hash mismatch: {file.Key}");
  }
  if(requireReal && (!File.Exists(PathRules.Confined(root,corpus.ConfigurationFile)) || corpus.ExtensionSources.Count==0 || corpus.IncludedSources.Count==0))throw new DocForgeException("DOC_CORPUS_SCOPE","Real-manual gate needs executable configuration, an extension, and included/generated content.");
  foreach(string path in corpus.ExtensionSources.Concat(corpus.IncludedSources))if(!corpus.FileHashes.ContainsKey(path))throw new DocForgeException("DOC_CORPUS_SCOPE",$"Corpus scope file has no pinned hash: {path}");
  return corpus;
 }
}
