using System.Text.Json.Nodes;
using System.Xml.Linq;
namespace DocForge.Build;
public static class Verification
{
 public static SortedDictionary<string,string> Inputs(string root)
 {
  var files=new SortedDictionary<string,string>(StringComparer.Ordinal);
  foreach(string directory in new[]{"src","tests","tools","examples",".config",".github","requirements","docs"})
   foreach(string path in Data.Files(Path.Combine(root,directory)).Where(p=>!p.Split(Path.DirectorySeparatorChar).Contains("__pycache__")))files[Data.Relative(root,path)]=Data.HashFile(path);
  foreach(string name in new[]{"Directory.Build.targets","Directory.Packages.props","NuGet.Config","nuget.config","packages.lock.json",".gitattributes","DocForge.slnx","Directory.Build.props","global.json","README.md","THIRD-PARTY-NOTICES.txt","build.proj"}) if(File.Exists(Path.Combine(root,name)))files[name]=Data.HashFile(Path.Combine(root,name));
  foreach(string name in new[]{"iterations/evidence-index.json","iterations/evidence.json","iterations/journal.jsonl"})if(File.Exists(Path.Combine(root,name)))files[name]=Data.HashFile(Path.Combine(root,name));
  string runs=Path.Combine(root,"iterations/runs");if(Directory.Exists(runs))foreach(string run in Directory.EnumerateDirectories(runs).Order(StringComparer.Ordinal)){string journal=Path.Combine(run,"journal.jsonl");if(File.Exists(journal))files[Data.Relative(root,journal)]=Data.HashFile(journal);}
  foreach(string evidence in new[]{Path.Combine(root,"iterations")}.Concat(Directory.Exists(runs)?Directory.EnumerateDirectories(runs):[])){
   foreach(string path in Data.Numbered(evidence).Concat(Data.Files(Path.Combine(evidence,"checkpoints"))))files[Data.Relative(root,path)]=Data.HashFile(path);
  }
  return files;
 }
 public static void Capture(string root,string directory)=>Data.Write(Path.Combine(directory,"inputs.json"),new{schemaVersion=2,sourceParent=Commands.Git(root,"rev-parse","HEAD"),runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,architecture=System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),files=Inputs(root)});
 public static JsonNode ReadCapture(string directory){
  var capture=Data.Read(Path.Combine(directory,"inputs.json"));Data.Require(capture is JsonObject&&capture["files"] is JsonObject,"Invalid source capture: files must be an object.");
  foreach(var (path,value) in capture["files"]!.AsObject()){
   Data.Require(path.Length>0&&!path.Contains('\\')&&!Path.IsPathRooted(path)&&!path.Split('/').Any(p=>p is "" or "." or ".."),"Invalid source capture path: "+path);
   Data.Require(value is JsonValue v&&v.TryGetValue<string>(out var hash)&&System.Text.RegularExpressions.Regex.IsMatch(hash,@"\A[0-9a-f]{64}\z"),"Invalid source capture hash: "+path);
  }
  return capture;
 }
 public static void Check(string root,string directory){
  var before=ReadCapture(directory)["files"]!.AsObject();var after=Inputs(root);
  var changed=before.Select(p=>p.Key).Union(after.Keys,StringComparer.Ordinal).Order(StringComparer.Ordinal).Where(path=>!before.ContainsKey(path)||!after.ContainsKey(path)||Data.Text(before[path])!=after[path]).ToArray();
  Data.Require(changed.Length==0,"Source changed during independent verification: "+string.Join(", ",changed.Take(20))+(changed.Length>20?$" (+{changed.Length-20} more)":""));
 }
 public static int Report(string directory)
 {
  var paths=Data.Files(directory).Where(p=>Path.GetFileName(p)=="results.trx"&&!Data.Relative(directory,p).StartsWith("test-work/",StringComparison.Ordinal)).ToArray();Data.Require(paths.Length==1,"Expected exactly one NUnit results file.");
  var xml=XDocument.Load(paths[0]);XNamespace ns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
  var results=xml.Descendants(ns+"UnitTestResult").ToArray();var counts=new[]{"Passed","Failed","NotExecuted"}.ToDictionary(k=>k,k=>results.Count(r=>(string?)r.Attribute("outcome")==k));
  var unexpected=results.Select(r=>(string?)r.Attribute("outcome")??"").Except(["Passed","NotExecuted"]).Order(StringComparer.Ordinal).ToArray();
  string? summary=(string?)xml.Descendants(ns+"ResultSummary").SingleOrDefault()?.Attribute("outcome");
  bool passed=counts["Passed"]>0 && unexpected.Length==0 && summary is "Completed" or "Passed";
  var capture=Path.Combine(directory,"inputs.json");
  // The enclosing MSBuild process still owns graph.binlog until this command returns.
  var artifacts=Data.Files(directory).Where(p=>Path.GetFileName(p) is not ("verification.json" or "graph.binlog")&&!Data.Relative(directory,p).StartsWith("compiled/",StringComparison.Ordinal)&&!Data.Relative(directory,p).StartsWith("test-work/",StringComparison.Ordinal)).ToDictionary(p=>Data.Relative(directory,p),Data.HashFile);
  Data.Write(Path.Combine(directory,"verification.json"),new{schemaVersion=1,sourceParent=Data.Read(capture)["sourceParent"]?.DeepClone(),sourceDigest=Data.HashFile(capture),platform=System.Runtime.InteropServices.RuntimeInformation.OSDescription,tests=counts,unexpectedOutcomes=unexpected,resultSummaryOutcome=summary,outcome=passed?"passed":"failed",scope="Independent current-worktree verification; historical evidence is unchanged.",artifacts});
  Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new{outcome=passed?"passed":"failed",tests=counts}));return passed?0:1;
 }
}
