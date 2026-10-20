using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.IO.Compression;
namespace DocForge.Build;
public static class HistoricalAudit
{
 public const string Frozen="c69ad6d532defccb58d4486ceb955e002897a57d",Baseline="b866c617350890fc084666583e1d090f3bc22379";
 static string Digest(byte[] data){try{return Data.Hash(new UTF8Encoding(false,true).GetBytes(new UTF8Encoding(false,true).GetString(data).TrimStart('\uFEFF').Replace("\r\n","\n")));}catch(DecoderFallbackException){return Data.Hash(data);}}
 public static void VerifyFrozenFile(string root,string revision,string relative)=>Data.Require(Digest(File.ReadAllBytes(Path.Combine(root,relative)))==Digest(Commands.GitBytes(root,"show",revision+":"+relative)),relative+": historical evidence changed");
 public static void Execute(string root,string revision=Frozen)
 {
  revision=Commands.Git(root,"rev-parse","--verify","--end-of-options",revision+"^{commit}");string run=Path.Combine(root,"iterations/runs/evolution-20261019");
  // Read one immutable Git archive rather than spawning a process for every captured file.
  using var memory=new MemoryStream(Commands.GitBytes(root,"archive","--format=zip",revision));using var archive=new ZipArchive(memory);
  byte[] FrozenBytes(string path){var entry=archive.GetEntry(path)??throw new InvalidDataException("Missing frozen object: "+path);using var stream=entry.Open();using var bytes=new MemoryStream();stream.CopyTo(bytes);return bytes.ToArray();}
  var frozen=new[]{Path.Combine(run,"journal.jsonl"),Path.Combine(run,"checkpoints/300-inputs.json"),Path.Combine(root,"iterations/journal.jsonl"),Path.Combine(root,"iterations/runs/coverage-20261018/journal.jsonl")}.Concat(Data.Numbered(Path.Combine(run,"checkpoints")));
  foreach(string path in frozen)Data.Require(Digest(File.ReadAllBytes(path))==Digest(FrozenBytes(Data.Relative(root,path))),path+": historical evidence changed");
  var history=File.ReadLines(Path.Combine(run,"journal.jsonl")).Select(l=>JsonNode.Parse(l)!).ToArray();Data.Require(history.Select(x=>x["iteration"]!.GetValue<int>()).SequenceEqual(Enumerable.Range(1,300)),"Expected exactly 300 new iterations");
  var known=Data.Read(Path.Combine(root,"requirements/requirements.json"))["requirements"]!.AsArray().Select(r=>Data.Text(r!["id"])).ToHashSet();
  foreach(var item in history)Data.Require(item["requirements"]!.AsArray().Count>0&&item["requirements"]!.AsArray().All(n=>known.Contains(Data.Text(n)))&&item["files"]!.AsArray().Count>0&&item["sha256"] is not null,"Invalid historical iteration");
  var groups=Commands.Git(root,"log","--format=%s",Baseline+".."+revision).Split('\n').Select(s=>Regex.Match(s,@"^Evolution (\d{3})-(\d{3}):")).Where(m=>m.Success).Select(m=>(int.Parse(m.Groups[1].Value),int.Parse(m.Groups[2].Value))).OrderBy(g=>g.Item2).ToArray();Data.Require(groups.SequenceEqual(Enumerable.Range(1,12).Select(n=>(n*25-24,n*25))),"Expected twelve checkpoint batch commits");
  for(int number=25;number<=300;number+=25){
   var report=Data.Read(Path.Combine(run,$"checkpoints/{number:000}.json"));Data.Require(Data.Text(report["outcome"])=="passed"&&report["buildSucceeded"]!.GetValue<bool>(),"Failed historical build");Commands.Git(root,"merge-base","--is-ancestor",Data.Text(report["sourceParent"]),revision);
   if(number%50!=0)continue;Data.Require(report["tests"]!["Failed"]!.GetValue<int>()==0&&report["tests"]!["Passed"]!.GetValue<int>()>0,"Failed historical NUnit checkpoint");
   foreach(var (name,hash) in report["artifacts"]!.AsObject()){string path=Path.Combine(run,$"checkpoints/{number:000}",name);Data.Require(Data.HashFile(path)==Data.Text(hash)&&Data.Hash(FrozenBytes(Data.Relative(root,path)))==Data.Text(hash),"Historical artifact byte hash: "+path);}
   string summary=Path.Combine(run,$"checkpoints/{number:000}/reportgenerator-summary.json");Data.Require(Data.HashFile(summary)==Data.Text(report["reportGeneratorSummarySha256"])&&JsonNode.DeepEquals(Data.Read(summary)["summary"],report["reportGeneratorSummary"])&&Data.Hash(FrozenBytes(Data.Relative(root,summary)))==Data.Text(report["reportGeneratorSummarySha256"]),"Historical ReportGenerator summary mismatch");
   foreach(string metric in new[]{"lineRate","branchRate"}){double rate=report["coverage"]![metric]!.GetValue<double>();Data.Require(rate is >=0 and <=1,"Invalid historical coverage");}
  }
  foreach(var (path,hash) in Data.Read(Path.Combine(run,"checkpoints/300-inputs.json"))["files"]!.AsObject())Data.Require(Digest(FrozenBytes(path))==Data.Text(hash),"Final committed source differs from tested capture: "+path);
  foreach(string path in new[]{"iterations/journal.jsonl","iterations/runs/coverage-20261018/journal.jsonl"})Data.Require(Commands.Git(root,"rev-parse",Baseline+":"+path)==Commands.Git(root,"rev-parse",revision+":"+path),"Earlier journal changed");
  Console.WriteLine("300 records, 12 checkpoint commits/builds, 6 NUnit/Coverlet checkpoints and exact frozen source/artifacts verified.");
 }
}
