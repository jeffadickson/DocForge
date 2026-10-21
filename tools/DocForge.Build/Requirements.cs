using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
namespace DocForge.Build;
public static class Requirements
{
 static readonly string[] Fields=["UID","STATUS","TAGS","TITLE","MILESTONE","SOURCE","OWNER","EVIDENCE","STATEMENT","VERIFICATION"];
 static string Slug(string title)=>Regex.Replace(title.ToLowerInvariant(),"[^a-z0-9 -]","").Replace(' ','-');
 static string[] Headings(string text)=>Regex.Matches(Regex.Replace(text,@"(?ms)^~~~[^\n]*\n.*?^~~~[ \t]*$",""),@"(?m)^## (.+)$").Select(m=>m.Groups[1].Value.TrimEnd('\r')).ToArray();
 public static JsonArray Read(string root)
 {
  string text=File.ReadAllText(Path.Combine(root,"requirements/docforge.sdoc")).Replace("\r\n","\n");var rows=new JsonArray();
  foreach(string raw in Regex.Split(text,@"(?m)^\[REQUIREMENT\]\n").Skip(1)){
   string body=Regex.Split(raw,@"(?m)^\[\[")[0].Trim();string[] parts=body.Split("\nRELATIONS:\n",2,StringSplitOptions.None);var data=new Dictionary<string,string>();string[] lines=parts[0].Split('\n');
   for(int i=0;i<lines.Length;i++){
    if(string.IsNullOrWhiteSpace(lines[i]))continue;var m=Regex.Match(lines[i],@"^([A-Z_]+):\s*(.*)$");Data.Require(m.Success&&Fields.Contains(m.Groups[1].Value),"Unsupported catalogue line: "+lines[i]);
    string key=m.Groups[1].Value,value=m.Groups[2].Value;Data.Require(!data.ContainsKey(key),"Duplicate field "+key);
    if(value==">>>"){var content=new List<string>();while(++i<lines.Length&&lines[i]!="<<<")content.Add(lines[i]);Data.Require(i<lines.Length,"Unterminated field "+key);value=string.Join('\n',content);}
    data.Add(key,value);
   }
   Data.Require(data.Count==Fields.Length&&Fields.All(k=>data.TryGetValue(k,out string? v)&&v.Length>0),"Missing/empty fields");string? parent=null;
   if(parts.Length==2){var m=Regex.Match(parts[1].Trim(),@"^- TYPE: Parent\n  VALUE: (DOC-\d{3})$");Data.Require(m.Success,"Unsupported relations");parent=m.Groups[1].Value;}
   rows.Add(new JsonObject{["id"]=data["UID"],["parent"]=parent,["milestone"]=data["MILESTONE"],["title"]=data["TITLE"],["requirement"]=data["STATEMENT"],["acceptance"]=data["VERIFICATION"],["status"]=data["STATUS"],["owner"]=data["OWNER"],["evidence"]=data["EVIDENCE"]=="None"?new JsonArray():new JsonArray(data["EVIDENCE"]),["source"]=data["SOURCE"],["kind"]=parent is null?"Baseline":"Refinement"});
  }
  return rows;
 }
 public static void ValidateVerified(string root,JsonArray rows){
  var verified=rows.Where(r=>Data.Text(r!["status"])=="Verified").ToArray();if(verified.Length==0)return;var eligible=ClosureEvidence.Validate(root,rows);
  foreach(var row in verified){string id=Data.Text(row!["id"]);Data.Require(eligible.Contains(id),"Verified status lacks a bound closure claim: "+id);Data.Require(row["evidence"] is JsonArray evidence&&evidence.Count==1&&Data.Text(evidence[0])==ClosureEvidence.Ledger+"#/requirements/"+id,"Verified evidence reference is not the bound closure: "+id);}
 }
 public static void Execute(string root,bool generate)
 {
  var rows=Read(root);var ids=rows.Select(r=>Data.Text(r!["id"])).ToArray();Data.Require(ids.Length>0&&ids.Distinct(StringComparer.Ordinal).Count()==ids.Length,"Empty catalogue or duplicate UID");
  var original=Data.Read(Path.Combine(root,"requirements/archive/baseline-r5.json"))["requirements"]!.AsArray().ToDictionary(r=>Data.Text(r!["id"]),r=>r!);
  var byId=rows.ToDictionary(r=>Data.Text(r!["id"]),r=>r!);
  foreach(var (id,old) in original){Data.Require(byId.ContainsKey(id)&&byId[id]["parent"] is null,"Missing/changed baseline identity "+id);string oldRequirement=Data.Text(old["requirement"]);Data.Require(Data.Text(byId[id]["requirement"])=="DocForge shall "+char.ToLowerInvariant(oldRequirement[0])+oldRequirement[1..]&&Data.Text(byId[id]["acceptance"])==Data.Text(old["acceptance"]),"Changed archived baseline behavior "+id);}
  string manual=File.ReadAllText(Path.Combine(root,"docs/developer-manual.md")).Replace("\r\n","\n");var headings=Headings(manual);var anchors=headings.Select(Slug).ToHashSet();var statements=new HashSet<string>(StringComparer.Ordinal);
  foreach(var row in rows.Select(r=>r!)){
   string id=Data.Text(row["id"]),statement=Data.Text(row["requirement"]),status=Data.Text(row["status"]),source=Data.Text(row["source"]);string? parent=row["parent"]?.GetValue<string>();
   Data.Require(Regex.IsMatch(id,@"^DOC-\d{3}$")&&new[]{"M1","M2","M3","M4"}.Contains(Data.Text(row["milestone"])),"Invalid identity/milestone "+id);
   Data.Require(new[]{"Proposed","Approved","Implemented","Verified"}.Contains(status)&&(status!="Verified"||row["evidence"]!.AsArray().Count>0),"Unverified requirement incorrectly marked complete "+id);
   Data.Require(statement.StartsWith("DocForge shall ",StringComparison.Ordinal)&&statements.Add(statement),"Missing normative statement or duplicate behavior "+id);
   if(parent is not null)Data.Require(original.ContainsKey(parent)&&source.StartsWith("docs/developer-manual.md#",StringComparison.Ordinal)&&anchors.Contains(source[25..]),"Broken manual source/parent "+id);
   else Data.Require(original.ContainsKey(id),"New baseline without provenance "+id);
  }
  ValidateVerified(root,rows);
  int baseline=rows.Count(r=>Data.Text(r!["kind"])=="Baseline");
  var register=new List<string>{"# DocForge requirements register","","Generated from [docforge.sdoc](docforge.sdoc). Edit the StrictDoc source, then run dotnet run --project tools/DocForge.Build -- requirements --generate.","",$"{rows.Count} requirements: {baseline} preserved capability parents and {rows.Count-baseline} manual-derived refinements. Statuses: "+string.Join(", ",rows.GroupBy(r=>Data.Text(r!["status"])).OrderBy(g=>g.Key,StringComparer.Ordinal).Select(g=>$"{g.Key}={g.Count()}"))+".","Only requirements with their full bound acceptance evidence may be Verified. Scoped implementation/checkpoint associations are linked through EVIDENCE; these do not establish blanket verification. Metadata checks and StrictDoc export do not verify product behavior.","","| UID | Parent | Milestone | Status | Requirement | Verification |","| --- | --- | --- | --- | --- | --- |"};
  foreach(var row in rows.Select(r=>r!))register.Add("| "+string.Join(" | ",new[]{"id","parent","milestone","status","requirement","acceptance"}.Select(k=>Data.Text(row[k]).Replace("|","\\|").Replace("\n"," ")))+" |");
  var coverage=new List<string>{"# Manual requirements traceability","","Generated from the canonical StrictDoc source. Sources identify the manual section used to derive each refinement.","Section traceability does not establish that every sentence is normative or that any acceptance test has passed.","","| Manual section | Requirement UIDs |","| --- | --- |"};
  foreach(string heading in headings){string anchor=Slug(heading);var linked=rows.Where(r=>Data.Text(r!["source"])=="docs/developer-manual.md#"+anchor).Select(r=>Data.Text(r!["id"])).ToList();if(anchor=="delivery-milestones")linked.AddRange(original.Keys);if(anchor=="verification")linked.AddRange(["DOC-010","DOC-018","DOC-026"]);Data.Require(linked.Count>0,"Manual section has no requirement mapping: "+heading);coverage.Add($"| [{heading}](developer-manual.md#{anchor}) | {string.Join(", ",linked)} |");}
  coverage.AddRange(["","## Open design decisions","","Package/runtime targets, parser versions, real-manual corpus, Python environment-lock schema/creation command and measured performance budgets still need engineering decisions. These are not presented as implemented capabilities.","","The original DOC-001 through DOC-030 IDs and verification text are preserved in requirements/archive/baseline-r5.json. Refinements add detail without renumbering those parents."]);
  var json=new JsonObject{["schemaVersion"]=2,["project"]="DocForge",["revision"]=7,["canonicalSource"]="requirements/docforge.sdoc",["canonicalSha256"]=Data.Hash(System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(Path.Combine(root,"requirements/docforge.sdoc")).Replace("\r\n","\n"))),["trackerStatus"]="Canonical StrictDoc catalogue",["requirements"]=rows};
  string catalogue=Path.Combine(root,"requirements/requirements.json");if(generate)Data.Write(catalogue,json);else Data.Require(JsonNode.DeepEquals(Data.Read(catalogue),json),"Generated requirements JSON is stale");
  foreach(var (relative,content) in new[]{("requirements/register.md",string.Join('\n',register)+"\n"),("docs/requirements-traceability.md",string.Join('\n',coverage)+"\n")}){string path=Path.Combine(root,relative);if(generate)File.WriteAllText(path,content);else Data.Require(File.ReadAllText(path).Replace("\r\n","\n")==content,"Generated view is stale: "+relative);}
  Console.WriteLine($"{rows.Count} requirements ({baseline} baseline + {rows.Count-baseline} refinements), IDs, parents, source anchors and views valid.");
 }
}
