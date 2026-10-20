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
  foreach(string name in new[]{"DocForge.slnx","Directory.Build.props","global.json","README.md","THIRD-PARTY-NOTICES.txt","build.proj"}) if(File.Exists(Path.Combine(root,name)))files[name]=Data.HashFile(Path.Combine(root,name));
  return files;
 }
 public static void Capture(string root,string directory)=>Data.Write(Path.Combine(directory,"inputs.json"),new{sourceParent=Commands.Git(root,"rev-parse","HEAD"),files=Inputs(root)});
 public static void Check(string root,string directory)=>Data.Require(JsonNode.DeepEquals(Data.Read(Path.Combine(directory,"inputs.json"))["files"],System.Text.Json.JsonSerializer.SerializeToNode(Inputs(root))),"Source changed during independent verification.");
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
