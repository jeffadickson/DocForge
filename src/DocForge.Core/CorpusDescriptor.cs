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
  if(string.IsNullOrWhiteSpace(corpus.LicenseFile) || !corpus.FileHashes.ContainsKey(corpus.LicenseFile) || !corpus.FileHashes.ContainsKey("conf.py"))throw new DocForgeException("DOC_CORPUS_SCOPE","License and executable configuration must be pinned in the corpus hashes.");
  if(corpus.Kind is not ("real-manual" or "synthetic"))throw new DocForgeException("DOC_CORPUS_SCHEMA","Corpus kind must explicitly be real-manual or synthetic.");
  if(requireReal && corpus.Kind!="real-manual")throw new DocForgeException("DOC_CORPUS_SYNTHETIC","A synthetic fixture cannot satisfy the real-manual acceptance gate.");
  if(!File.Exists(PathRules.Confined(build.SourceRoot,corpus.LicenseFile)))throw new DocForgeException("DOC_CORPUS_LICENSE","Corpus license provenance file is missing.");
  foreach(var file in corpus.FileHashes) {
   string path=PathRules.Confined(build.SourceRoot,file.Key);
   if(!File.Exists(path) || !RenderCache.Hash(await File.ReadAllBytesAsync(path,token)).Equals(file.Value,StringComparison.OrdinalIgnoreCase))throw new DocForgeException("DOC_CORPUS_HASH",$"Corpus source hash mismatch: {file.Key}");
  }
  if(requireReal && (!File.Exists(Path.Combine(build.SourceRoot,"conf.py")) || corpus.ExtensionSources.Count==0 || corpus.IncludedSources.Count==0))throw new DocForgeException("DOC_CORPUS_SCOPE","Real-manual gate needs executable configuration, an extension, and included/generated content.");
  foreach(string path in corpus.ExtensionSources.Concat(corpus.IncludedSources))if(!corpus.FileHashes.ContainsKey(path))throw new DocForgeException("DOC_CORPUS_SCOPE",$"Corpus scope file has no pinned hash: {path}");
  return corpus;
 }
}
