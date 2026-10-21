using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
namespace DocForge.Build;
public static class ClosureEvidence
{
 public const string Ledger="requirements/closure-evidence.json";
 public static string AcceptanceHash(string acceptance)=>Data.Hash(Encoding.UTF8.GetBytes(acceptance));
 public static IReadOnlySet<string> Validate(string root,JsonArray rows){
  var ledger=Data.Read(Path.Combine(root,Ledger));Data.Require(ledger is JsonObject&&ledger["schemaVersion"]?.GetValue<int>()==1,"Unsupported closure ledger schema.");
  Data.Require(ledger["requirements"] is JsonObject&&ledger["runs"] is JsonArray,"Closure claims and runs are required.");
  var claims=ledger["requirements"]!.AsObject();var byId=rows.ToDictionary(r=>Data.Text(r!["id"]),r=>r!);var required=new Dictionary<string,string[]>();
  Data.Require(claims.Count>0,"Closure ledger contains no claims.");
  foreach(var (id,claim) in claims){Data.Require(byId.ContainsKey(id)&&claim is JsonObject,"Unknown or malformed closure claim: "+id);
   string statement=Data.Text(byId[id]["requirement"]);Data.Require(Data.Text(claim!["requirement"])==statement&&Data.Text(claim["requirementSha256"])==AcceptanceHash(statement),"Stale normative binding: "+id);string acceptance=Data.Text(byId[id]["acceptance"]);Data.Require(Data.Text(claim!["acceptance"])==acceptance&&Data.Text(claim["acceptanceSha256"])==AcceptanceHash(acceptance),"Stale acceptance binding: "+id);
   Data.Require(claim["tests"] is JsonArray tests&&tests.Count>0&&tests.Count<=64,"Closure tests are required: "+id);
   var names=claim["tests"]!.AsArray().Select(Data.Text).ToArray();Data.Require(names.All(n=>Regex.IsMatch(n,@"\AClosure[0-9]{3}_[A-Za-z0-9_]+\z"))&&names.Distinct(StringComparer.Ordinal).Count()==names.Length,"Invalid or duplicate closure test: "+id);Data.Require(names.All(n=>n.StartsWith("Closure"+id[4..]+"_",StringComparison.Ordinal)),"Closure test does not match its requirement identity: "+id);required.Add(id,names);
   // CLAIM
  }
  // CLAIMS
  string commit=Data.Text(ledger["sourceCommit"]);var expectedInputs=CheckCode(root,commit);var platforms=new HashSet<string>(StringComparer.Ordinal);
  foreach(var run in ledger["runs"]!.AsArray()){
   Data.Require(run is JsonObject,"Invalid closure run.");string platform=Data.Text(run!["platform"]);Data.Require(platform is "windows" or "linux"&&platforms.Add(platform),"Duplicate or unknown closure platform.");var (report,capture,trx)=ReadRun(root,run);CheckCapture(capture,expectedInputs);
   Data.Require(Data.Text(report["sourceParent"])==commit&&Data.Text(capture["sourceParent"])==commit,"Closure run source commit mismatch.");string os=Data.Text(report["platform"]);Data.Require(platform=="windows"?os.Contains("Windows",StringComparison.OrdinalIgnoreCase):os.Contains("Linux",StringComparison.OrdinalIgnoreCase)||os.Contains("Ubuntu",StringComparison.OrdinalIgnoreCase),"Closure platform evidence mismatch.");
   var results=Results(trx,report);foreach(var (id,names) in required)foreach(string name in names)Data.Require(results.TryGetValue(name,out var outcomes)&&outcomes.Length==1&&outcomes[0]=="Passed","Required closure test did not pass exactly once: "+id+" / "+name);
  }
  Data.Require(platforms.SetEquals(["windows","linux"]),"Windows and Linux closure runs are required.");
  // RUNS
  return claims.Select(p=>p.Key).ToHashSet(StringComparer.Ordinal);
 }
 static string FileUnder(string root,string relative){string path=ReleasePair.Confined(root,relative);string current=Path.GetFullPath(root);foreach(string segment in Data.Relative(root,path).Split('/')){current=Path.Combine(current,segment);Data.Require(!Path.Exists(current)||(File.GetAttributes(current)&FileAttributes.ReparsePoint)==0,"Linked closure evidence is forbidden.");}return path;}
 static void HashMatches(string path,string expected){Data.Require(Regex.IsMatch(expected,@"\A[0-9a-f]{64}\z")&&File.Exists(path)&&Data.HashFile(path)==expected,"Closure evidence hash mismatch: "+Path.GetFileName(path));}
 static (JsonNode Report,JsonNode Capture,string Trx) ReadRun(string root,JsonNode run){
  string directory=FileUnder(root,Data.Text(run["directory"]));string report=FileUnder(directory,"verification.json"),capture=FileUnder(directory,"inputs.json"),trx=FileUnder(directory,"results.trx");
  HashMatches(report,Data.Text(run["reportSha256"]));var record=Data.Read(report);HashMatches(capture,Data.Text(record["sourceDigest"]));HashMatches(capture,Data.Text(record["artifacts"]?["inputs.json"]));HashMatches(trx,Data.Text(record["artifacts"]?["results.trx"]));
  Data.Require(Data.Text(record["outcome"])=="passed","Closure run did not pass.");return(record,Verification.ReadCapture(directory),trx);
 }
 static Dictionary<string,string[]> Results(string path,JsonNode report){
  using var reader=XmlReader.Create(path,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=64L*1024*1024});var xml=XDocument.Load(reader);XNamespace ns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
  Data.Require(xml.Root?.Name==ns+"TestRun"&&xml.Root.Elements(ns+"Results").Count()==1,"Invalid closure TRX root/results.");var results=xml.Root!.Element(ns+"Results")!.Elements().ToArray();Data.Require(results.Length>0&&results.All(r=>r.Name==ns+"UnitTestResult"),"Invalid closure test records.");
  Data.Require(results.All(r=>(string?)r.Attribute("outcome") is "Passed" or "NotExecuted"),"Unsuccessful closure test outcome.");foreach(string outcome in new[]{"Passed","Failed","NotExecuted"})Data.Require(report["tests"]?[outcome]?.GetValue<int>()==results.Count(r=>(string?)r.Attribute("outcome")==outcome),"Closure result totals disagree.");
  Data.Require(xml.Root.Elements(ns+"ResultSummary").Count()==1&&(string?)xml.Root.Element(ns+"ResultSummary")!.Attribute("outcome") is "Completed" or "Passed","Unsuccessful closure summary.");
  return results.GroupBy(r=>(string?)r.Attribute("testName")??"",StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.Select(r=>(string?)r.Attribute("outcome")??"").ToArray(),StringComparer.Ordinal);
 }
 static readonly string[] CodeRoots=["src","tests","tools","examples",".config",".github",".gitattributes","packages.lock.json","docs/developer-manual.md","THIRD-PARTY-NOTICES.txt","global.json","build.proj","Directory.Build.props","Directory.Build.targets","Directory.Packages.props","NuGet.Config","nuget.config","DocForge.slnx"];
 static Dictionary<string,HashSet<string>> CheckCode(string root,string commit){
  Data.Require(Regex.IsMatch(commit,@"\A[0-9a-f]{40}\z"),"Full closure source commit required.");
  _=Commands.Git(root,new[]{"diff","--exit-code",commit,"--"}.Concat(CodeRoots).ToArray());
  var expected=Commands.Git(root,new[]{"ls-tree","-r","--name-only",commit,"--"}.Concat(CodeRoots).ToArray()).Split('\n',StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
  var actual=CodeRoots.SelectMany(p=>Directory.Exists(Path.Combine(root,p))?Data.Files(Path.Combine(root,p)):File.Exists(Path.Combine(root,p))?[Path.Combine(root,p)]:Array.Empty<string>()).Select(p=>Data.Relative(root,p)).ToHashSet(StringComparer.Ordinal);
  Data.Require(expected.SetEquals(actual),"Closure code input set changed, including untracked inputs.");
  return actual.ToDictionary(p=>p,p=>AllowedHashes(File.ReadAllBytes(Path.Combine(root,p))),StringComparer.Ordinal);
 }
 static HashSet<string> AllowedHashes(byte[] bytes){var hashes=new HashSet<string>(StringComparer.Ordinal){Data.Hash(bytes)};try{string text=new UTF8Encoding(false,true).GetString(bytes);if(!text.Contains((char)0)){string lf=text.Replace("\r\n","\n");hashes.Add(Data.Hash(Encoding.UTF8.GetBytes(lf)));hashes.Add(Data.Hash(Encoding.UTF8.GetBytes(lf.Replace("\n","\r\n"))));}}catch(DecoderFallbackException){}return hashes;}
 static void CheckCapture(JsonNode capture,Dictionary<string,HashSet<string>> expected){var files=capture["files"]!.AsObject();var scoped=files.Where(p=>CodeRoots.Any(r=>p.Key==r||p.Key.StartsWith(r+"/",StringComparison.Ordinal))).ToDictionary(p=>p.Key,p=>Data.Text(p.Value),StringComparer.Ordinal);Data.Require(expected.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(scoped.Keys),"Captured closure input set differs from approved source.");foreach(var (path,hash) in scoped)Data.Require(expected[path].Contains(hash),"Captured closure input changed: "+path);}
 // HELPERS
}