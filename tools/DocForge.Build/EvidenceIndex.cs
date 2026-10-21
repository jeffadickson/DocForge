using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
namespace DocForge.Build;
public static class EvidenceIndex
{
 public static JsonObject Generate(string root)
 {
  var requirements=new JsonObject();foreach(var row in Data.Read(Path.Combine(root,"requirements/requirements.json"))["requirements"]!.AsArray().Select(r=>r!))requirements[Data.Text(row["id"])]=new JsonObject{["status"]=row["status"]?.DeepClone(),["acceptance"]=row["acceptance"]?.DeepClone(),["verification"]=Data.Text(row["status"])=="Verified"?"canonical-verified-see-bound-evidence":"full-acceptance-pending",["evidence"]=row["evidence"]?.DeepClone()??new JsonArray(),["assignments"]=new JsonArray(),["cases"]=new JsonArray()};
  var reports=new JsonArray();var reviews=new JsonArray();var unmapped=new JsonArray();var warnings=new JsonArray();
  var runs=new List<(string Name,string Path)>{("original-150",Path.Combine(root,"iterations"))};string runRoot=Path.Combine(root,"iterations/runs");if(Directory.Exists(runRoot))runs.AddRange(Directory.EnumerateDirectories(runRoot).Order(StringComparer.Ordinal).Select(p=>(Path.GetFileName(p),p)));
  foreach(var (name,directory) in runs){
   string journal=Path.Combine(directory,"journal.jsonl");if(File.Exists(journal))foreach(string line in File.ReadLines(journal).Where(l=>!string.IsNullOrWhiteSpace(l))){var item=JsonNode.Parse(line)!;var number=item["iteration"]??item["pass"];Data.Require(number is JsonValue v&&v.TryGetValue<int>(out _),"Missing iteration in "+journal);foreach(var uidNode in item["requirements"]!.AsArray()){string uid=Data.Text(uidNode);Data.Require(requirements.ContainsKey(uid),"Unknown requirement: "+uid);requirements[uid]!["assignments"]!.AsArray().Add(new JsonObject{["run"]=name,["iteration"]=number!.DeepClone(),["summary"]=item["summary"]?.DeepClone()??JsonValue.Create(""),["journal"]=Data.Relative(root,journal)});}}
   foreach(string path in Data.Numbered(Path.Combine(directory,"checkpoints"))){
    var report=Data.Read(path);string source=Data.Text(report["sourceCommit"]??report["sourceParent"]);bool buildOnly=report["buildSucceeded"]?.GetValue<bool>()==true&&report["tests"] is null&&!(report["cases"]?.AsArray().Count>0);bool platformMissing=report["platform"] is null;
    Data.Require(Regex.IsMatch(source,@"\A[0-9a-fA-F]{7,40}\z")&&((buildOnly&&platformMissing)||Data.Text(report["platform"]).Length>0),"Missing or invalid checkpoint provenance: "+path);
    Data.Require(report["checkpoint"]?.GetValue<int>()==int.Parse(Path.GetFileNameWithoutExtension(path),System.Globalization.CultureInfo.InvariantCulture)&&Data.Text(report["outcome"]) is "passed" or "failed","Invalid checkpoint identity/outcome: "+path);
    if(buildOnly&&platformMissing)warnings.Add(new JsonObject{["report"]=Data.Relative(root,path),["message"]="Historical build-only report did not record a platform; platform remains unknown."});
    if(source.Length<40)warnings.Add(new JsonObject{["report"]=Data.Relative(root,path),["message"]="Historical report records an abbreviated source identity; the index does not infer a full commit SHA."});
    reports.Add(new JsonObject{["kind"]=buildOnly?"build-only":"test-suite",["sourceIdentityKind"]=source.Length==40?"full-sha":"abbreviated-sha-unresolved",["run"]=name,["checkpoint"]=report["checkpoint"]!.DeepClone(),["outcome"]=report["outcome"]!.DeepClone(),["platform"]=report["platform"]?.DeepClone(),["source"]=source,["tests"]=report.AsObject().ContainsKey("tests")?report["tests"]?.DeepClone():new JsonObject{["passed"]=report["passed"]?.DeepClone(),["failed"]=report["failed"]?.DeepClone(),["skipped"]=report["skipped"]?.DeepClone()},["path"]=Data.Relative(root,path),["sha256"]=Data.HashFile(path)});
    foreach(var c in report["cases"]?.AsArray()??[]){var record=new JsonObject{["run"]=name,["checkpoint"]=report["checkpoint"]!.DeepClone(),["name"]=c!["name"]!.DeepClone(),["outcome"]=c["outcome"]!.DeepClone(),["report"]=Data.Relative(root,path)};var uids=c["requirements"]?.AsArray()??[];if(uids.Count==0)unmapped.Add(record.DeepClone());foreach(var node in uids){string uid=Data.Text(node);Data.Require(requirements.ContainsKey(uid),"Unknown requirement: "+uid);requirements[uid]!["cases"]!.AsArray().Add(record.DeepClone());}}
   }
   foreach(string path in Data.Numbered(directory)){var item=Data.Read(path);if(item["reviewer"] is not null)reviews.Add(new JsonObject{["run"]=name,["iteration"]=item["iteration"]!.DeepClone(),["decision"]=item["decision"]!.DeepClone(),["score"]=item["score"]!.DeepClone(),["path"]=Data.Relative(root,path),["sha256"]=Data.HashFile(path)});}
  }
  return new JsonObject{["schemaVersion"]=1,["scope"]="Assignments and explicit case associations only. Aggregate suite outcomes and reviewer scores are separate run evidence. Canonical statuses are retained; no full acceptance or cross-platform inference.",["requirements"]=requirements,["runReports"]=reports,["unmappedCases"]=unmapped,["provenanceWarnings"]=warnings,["productReviews"]=reviews};
 }
}
