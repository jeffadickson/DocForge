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
 public static void VerifyArtifacts(string directory){
  directory=Path.GetFullPath(directory);var report=Data.Read(Path.Combine(directory,"verification.json"));Data.Require(report["artifacts"] is JsonObject,"Invalid artifact manifest.");
  Data.Require(report["sourceDigest"] is JsonValue source&&source.TryGetValue<string>(out var sourceDigest)&&System.Text.RegularExpressions.Regex.IsMatch(sourceDigest,@"\A[0-9a-f]{64}\z"),"Invalid source digest.");
  string capture=Path.Combine(directory,"inputs.json");Data.Require(File.Exists(capture)&&(File.GetAttributes(capture)&FileAttributes.ReparsePoint)==0&&Data.HashFile(capture)==Data.Text(report["sourceDigest"]),"Source capture digest mismatch.");
  var failures=new List<string>();foreach(var (relative,value) in report["artifacts"]!.AsObject().OrderBy(p=>p.Key,StringComparer.Ordinal)){
   Data.Require(relative.Length>0&&!relative.Contains((char)92)&&!relative.Contains(':')&&!Path.IsPathRooted(relative)&&!relative.Split('/').Any(s=>s is "" or "." or ".."),"Invalid artifact path: "+relative);
   Data.Require(value is JsonValue v&&v.TryGetValue<string>(out var digest)&&System.Text.RegularExpressions.Regex.IsMatch(digest,@"\A[0-9a-f]{64}\z"),"Invalid artifact digest: "+relative);
   string path=directory;foreach(string segment in relative.Split('/')){path=Path.Combine(path,segment);Data.Require(!Path.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,"Artifact link is not permitted: "+relative);}string hash=Data.Text(value);if(!File.Exists(path))failures.Add(relative+": missing");else if(Data.HashFile(path)!=hash)failures.Add(relative+": changed");
  }
  Data.Require(failures.Count==0,"Artifact integrity failed: "+string.Join(", ",failures));
 }
 public static int Report(string directory)
 {
  var inputCapture=ReadCapture(directory);if(inputCapture["schemaVersion"]?.GetValue<int>()==2)JobTimeline.Write(directory);
  var paths=new[]{Path.Combine(directory,"results.trx")};Data.Require(File.Exists(paths[0]),"Expected root NUnit results.trx.");
  using var reader=System.Xml.XmlReader.Create(paths[0],new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=64L*1024*1024});var xml=XDocument.Load(reader);XNamespace ns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
  Data.Require(xml.Root?.Name==ns+"TestRun","Expected a TRX TestRun root.");Data.Require(xml.Root!.Elements(ns+"Results").Count()==1,"Expected one TRX Results container.");Data.Require(xml.Root.Element(ns+"Results")!.Elements().All(e=>e.Name==ns+"UnitTestResult"),"Unexpected TRX result element.");var results=xml.Root.Element(ns+"Results")!.Elements(ns+"UnitTestResult").ToArray();var counts=new[]{"Passed","Failed","NotExecuted"}.ToDictionary(k=>k,k=>results.Count(r=>(string?)r.Attribute("outcome")==k));
  var identities=results.Select(r=>(string?)r.Attribute("executionId")).Where(id=>!string.IsNullOrEmpty(id)).ToArray();Data.Require(identities.Distinct(StringComparer.Ordinal).Count()==identities.Length,"Duplicate TRX execution identity.");
  var unexpected=results.Select(r=>(string?)r.Attribute("outcome")??"").Except(["Passed","NotExecuted"]).Order(StringComparer.Ordinal).ToArray();
  Data.Require(xml.Root!.Elements(ns+"ResultSummary").Count()==1,"Expected one TRX ResultSummary.");string? summary=(string?)xml.Descendants(ns+"ResultSummary").SingleOrDefault()?.Attribute("outcome");
  Data.Require(xml.Root!.Element(ns+"ResultSummary")!.Elements(ns+"Counters").Count()<=1,"Duplicate TRX counters.");var counters=xml.Root.Element(ns+"ResultSummary")?.Element(ns+"Counters");
  bool Counter(string name,int actual)=>counters?.Attribute(name) is not {} attribute||int.TryParse(attribute.Value,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int declared)&&declared==actual;
  bool countersMatch=new[]{"error","timeout","aborted","inconclusive","passedButRunAborted","notRunnable","disconnected","warning","completed","inProgress","pending"}.All(name=>Counter(name,0))&&Counter("executed",results.Length-counts["NotExecuted"])&&Counter("total",results.Length)&&Counter("passed",counts["Passed"])&&Counter("failed",counts["Failed"])&&(Counter("notExecuted",counts["NotExecuted"])||Counter("notExecuted",0));
  bool passed=countersMatch&&counts["Passed"]>0 && unexpected.Length==0 && summary is "Completed" or "Passed";
  var skips=results.Where(r=>(string?)r.Attribute("outcome")=="NotExecuted").OrderBy(r=>(string?)r.Attribute("testName"),StringComparer.Ordinal).Select(r=>new{name=(string?)r.Attribute("testName")??"(unnamed)",reason=(string?)r.Element(ns+"Output")?.Element(ns+"ErrorInfo")?.Element(ns+"Message")??"No skip reason recorded."}).ToArray();
  string testIdentityDigest=Data.Hash(System.Text.Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(results.Select(r=>new{name=(string?)r.Attribute("testName")??"",outcome=(string?)r.Attribute("outcome")??""}).OrderBy(r=>r.name,StringComparer.Ordinal).ThenBy(r=>r.outcome,StringComparer.Ordinal))));
  var capture=Path.Combine(directory,"inputs.json");
  // The enclosing MSBuild process still owns graph.binlog until this command returns.
  var artifacts=Data.Files(directory).Where(p=>Path.GetFileName(p) is not ("verification.json" or "graph.binlog" or ".docforge-run.lock")&&!Data.Relative(directory,p).StartsWith("compiled/",StringComparison.Ordinal)&&!Data.Relative(directory,p).StartsWith("test-work/",StringComparison.Ordinal)).ToDictionary(p=>Data.Relative(directory,p),Data.HashFile);
  Data.Write(Path.Combine(directory,"verification.json"),new{schemaVersion=1,sourceParent=Data.Read(capture)["sourceParent"]?.DeepClone(),sourceDigest=Data.HashFile(capture),platform=System.Runtime.InteropServices.RuntimeInformation.OSDescription,testIdentityDigest,tests=counts,skips,countersMatch,reportedNotExecuted=(string?)counters?.Attribute("notExecuted"),unexpectedOutcomes=unexpected,resultSummaryOutcome=summary,outcome=passed?"passed":"failed",scope="Independent current-worktree verification; historical evidence is unchanged.",artifacts});
  Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new{outcome=passed?"passed":"failed",tests=counts}));return passed?0:1;
 }
}
