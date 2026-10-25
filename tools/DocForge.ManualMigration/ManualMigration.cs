using System.Text.Json;
using System.Text.RegularExpressions;
namespace DocForge.ManualMigration;

/// <summary>Reproducible migration of one licensed, pinned manual, not a Python extension host.</summary>
public static class PinnedManual
{
 public const string Revision="97515fa3a23ed287889eb172721e9504063d4309";
 public static string Example(string repository)=>Path.Combine(repository,"examples/migration-notfound");

 /// <summary>Prevents a frozen AutoAPI migration from being reused after its Python inputs change.</summary>
 public static void VerifyApiInputs(string repository,string destination)
 {
  using var descriptor=JsonDocument.Parse(File.ReadAllText(Path.Combine(repository,"tests/fixtures/real-manual/sphinx-notfound-page-1.1.0/corpus.json")));
  foreach(var item in descriptor.RootElement.GetProperty("fileHashes").EnumerateObject().Where(x=>x.Name.StartsWith("notfound/",StringComparison.Ordinal)))
   if(RenderCache.Hash(File.ReadAllBytes(PathRules.Confined(destination,item.Name)))!=item.Value.GetString())throw new InvalidDataException("Pinned AutoAPI input changed: "+item.Name);
 }

 /// <summary>Materializes verified original bytes into a new directory and records native adaptations separately.</summary>
 public static string Materialize(string repository,string destination,bool native=true)
 {
  if(Directory.Exists(destination)||File.Exists(destination))throw new IOException("Migration destination must not exist.");
  string fixture=Path.Combine(repository,"tests/fixtures/real-manual/sphinx-notfound-page-1.1.0");
  var corpus=JsonSerializer.Deserialize<CorpusDescriptor>(File.ReadAllText(Path.Combine(fixture,"corpus.json")),ConfigurationJson.Options)!;
  if(corpus.SourceRevision!=Revision||corpus.FileHashes.Count!=24)throw new InvalidDataException("Unexpected upstream corpus.");
  // Validate all bytes before creating the destination; never accept an edited API input silently.
  var files=corpus.FileHashes.ToDictionary(x=>x.Key,x=>Convert.FromBase64String(File.ReadAllText(PathRules.Confined(fixture,x.Key+".b64"))));
  foreach(var file in files)if(RenderCache.Hash(file.Value)!=corpus.FileHashes[file.Key])throw new InvalidDataException("Corpus hash mismatch: "+file.Key);
  using var generated=JsonDocument.Parse(File.ReadAllText(Path.Combine(Example(repository),"generated-reference.json")));
  if(generated.RootElement.GetProperty("revision").GetString()!=Revision)throw new InvalidDataException("Generated API revision mismatch.");
  foreach(var file in generated.RootElement.GetProperty("files").EnumerateObject())
   if(RenderCache.HashText(File.ReadAllText(PathRules.Confined(Example(repository),file.Name)).Replace("\r\n","\n"))!=file.Value.GetString())throw new InvalidDataException("Generated API hash mismatch: "+file.Name);
  Directory.CreateDirectory(destination);
  foreach(var file in files){string path=PathRules.Confined(destination,file.Key);Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllBytes(path,file.Value);}
  File.Copy(Path.Combine(fixture,"corpus.json"),Path.Combine(destination,"corpus.json"));
  if(!native)return destination;
  string docs=Path.Combine(destination,"docs");
  File.Copy(Path.Combine(destination,"LICENSE"),Path.Combine(docs,"LICENSE"));
  ApiAdaptation.Write(Example(repository),docs);
  // Sphinx recognizes standalone URLs and nosearch metadata. Keep authored content,
  // with explicit syntax adaptation rather than excluding difficult pages.
  foreach(string path in Directory.GetFiles(docs,"*.rst"))
  {
   string text=File.ReadAllText(path);
   text=Regex.Replace(text,@"(?m)^(\s*)(https?://[^\s<>]+)(\r?)$",m=>m.Groups[1].Value+"<"+m.Groups[2].Value+">"+m.Groups[3].Value);
   text=Regex.Replace(text,@"(?m)^(\.\. \[#[^\]]+\] )(https?://\S+)(\r?)$",m=>m.Groups[1].Value+"<"+m.Groups[2].Value.TrimEnd('\r')+">"+m.Groups[3].Value);
   if(Path.GetFileName(path)=="404.rst")text=":nosearch:\n"+text;
   if(Path.GetFileName(path)=="index.rst")text=text.Replace("404 page *using* this extension","404 page using this extension").Replace("404 page *without* this extension","404 page without this extension");
   File.WriteAllText(path,text);
  }
  var config=new BuildConfig{Source="docs",Entry="index.rst",Strict=true,Project="sphinx-notfound-page",Version="1.1.0",BasePath="/en/latest/",Components=[new ComponentInput("notfound","upstream-api","https://github.com/readthedocs/sphinx-notfound-page",Revision,ComponentSources.Digest(Path.Combine(destination,"notfound"),files.Where(f=>f.Key.StartsWith("notfound/")).Select(f=>new KeyValuePair<string,byte[]>(Path.Combine(destination,f.Key),f.Value))),"sphinx-notfound-page","1.1.0","en")],
   Replacements=new Dictionary<string,string>{{":cry:","😢"},{":heart:","❤️"},{":books:","📚"},{":earth_asia:","🌏"},{":gear:","⚙️"},{":art:","🎨"}},
   Navigation=new[]{"index.rst","installation.rst","configuration.rst","how-it-works.rst","get-involved.rst","who-is-using-it.rst","faq.rst","autoapi/notfound/index.rst","autoapi/notfound/extension/index.rst","autoapi/notfound/utils/index.rst"}.Select(x=>new NavigationEntry(x)).ToArray()};
  string configuration=Path.Combine(destination,"docforge.json");var json=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(config,ConfigurationJson.Options))!.AsObject();json.Remove("python");File.WriteAllText(configuration,json.ToJsonString(ConfigurationJson.Options));return configuration;
 }
}
