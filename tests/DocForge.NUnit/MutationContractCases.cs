using System.Text.Json.Nodes;
using DocForge;
using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
[NonParallelizable]
public sealed class MutationContractCases
{
 public static IEnumerable<TestCaseData> Cases(){var data=Data.Read(Path.Combine(Suite.Root,"tests/fixtures/input-mutations/cases.json"));foreach(var row in data["cases"]!.AsArray())yield return new TestCaseData(row!).SetName($"Mutation_{row!["id"]!.GetValue<int>():000}_{Data.Text(row["area"])}");}
 static void Error(string code,Action action){var error=Assert.Throws<DocForgeException>(action);Assert.That(error!.Diagnostic.Code,Is.EqualTo(code));}
 static string Text(JsonNode row,string key)=>Data.Text(row[key]);
 static string Evidence(TestProject p){p.Write("evidence/inputs.json","{\"sourceParent\":\"synthetic-unit-fixture\",\"files\":{}}");return Path.Combine(p.Root,"evidence");}
 static void Invalid(Action action,string message){var error=Assert.Catch<InvalidDataException>(action);Assert.That(error!.Message,Does.Contain(message));}
 [TestCaseSource(nameof(Cases))]public async Task MutatedInputHasSpecifiedOutcome(JsonNode row){
  var p=new TestProject();string area=Text(row,"area"),input=Text(row,"input"),expected=Text(row,"expected");
  switch(area){
   case "config":p.Write("docforge.json",input);Error(expected,()=>ConfigurationLoader.Read(p.ConfigPath));Assert.That(Directory.Exists(p.Output),Is.False);break;
   case "cli-valid":{var parsed=CommandLine.Parse(row["args"]!.AsArray().Select(Data.Text).ToArray());Assert.That(parsed.Command,Is.EqualTo(Text(row,"command")));Assert.That(parsed.Options.Count,Is.EqualTo(1));Assert.That(parsed.Get(Text(row,"key")),Is.EqualTo(Text(row,"value")));break;}
   case "cli":Error(expected,()=>CommandLine.Parse(row["args"]!.AsArray().Select(Data.Text).ToArray()));break;
   case "capture":{
    string d=Evidence(p);Data.Write(Path.Combine(d,"inputs.json"),new{files=new Dictionary<string,string>{{input,new string('a',64)}}});
    if(expected=="valid")Assert.That(Verification.ReadCapture(d)["files"]![input],Is.Not.Null);else Invalid(()=>Verification.ReadCapture(d),expected);break;
   }
   case "trx":{
    string d=Evidence(p);p.Write("evidence/results.trx","<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\"><Results>"+input+"</Results><ResultSummary outcome=\"Completed\">"+Text(row,"counters")+"</ResultSummary></TestRun>");
    if(expected=="invalid")Assert.Catch<InvalidDataException>(()=>Verification.Report(d));else Assert.That(Verification.Report(d),Is.EqualTo(int.Parse(expected,System.Globalization.CultureInfo.InvariantCulture)));break;
   }
   case "timeline":{
    string d=Evidence(p);string[] names=["requirements","documentation","evidence-index","audit","tests"];var start=DateTimeOffset.Parse("2026-01-01T00:00:00+00:00",System.Globalization.CultureInfo.InvariantCulture);
    for(int i=0;i<names.Length;i++){double a=input=="adjacent"?i:input=="overlap"?i:0;double b=input=="zero"?a:input=="overlap"?a+5:a+1;p.Write($"evidence/{names[i]}-started.txt",start.AddSeconds(a).ToString("O"));p.Write($"evidence/{names[i]}-finished.txt",start.AddSeconds(b).ToString("O"));}
    if(input=="failed")p.Write("evidence/tests-failed.txt",start.ToString("O"));
    else if(input.StartsWith("remove:",StringComparison.Ordinal))File.Delete(Path.Combine(d,input[7..]));
    else if(input.StartsWith("write:",StringComparison.Ordinal))p.Write("evidence/"+input[6..],Text(row,"value"));
    if(expected=="valid"){var checks=JobTimeline.Read(d);Assert.That(JobTimeline.Peak(checks),Is.EqualTo(row["peak"]!.GetValue<int>()));}else Invalid(()=>JobTimeline.Read(d),expected);break;
   }
   case "artifact":{
    string d=Evidence(p);p.Write("evidence/payload.txt","unchanged payload");var record=new JsonObject{["sourceDigest"]=Data.HashFile(Path.Combine(d,"inputs.json")),["artifacts"]=new JsonObject{["payload.txt"]=Data.HashFile(Path.Combine(d,"payload.txt"))}};
    switch(input){case "no-artifacts":record.Remove("artifacts");break;case "array-artifacts":record["artifacts"]=new JsonArray();break;case "no-digest":record.Remove("sourceDigest");break;case "number-digest":record["sourceDigest"]=42;break;case "null-artifact":record["artifacts"]!["payload.txt"]=null;break;case "boolean-artifact":record["artifacts"]!["payload.txt"]=true;break;case "uppercase":record["artifacts"]!["payload.txt"]=Data.HashFile(Path.Combine(d,"payload.txt")).ToUpperInvariant();break;case "missing-capture":File.Delete(Path.Combine(d,"inputs.json"));break;case "missing-payload":File.Delete(Path.Combine(d,"payload.txt"));break;case "unicode":p.Write("evidence/λ file.txt","bytes");record["artifacts"]!["λ file.txt"]=Data.HashFile(Path.Combine(d,"λ file.txt"));break;default:Assert.Fail("Unknown artifact mutation");break;}
    Data.Write(Path.Combine(d,"verification.json"),record);string before=Data.HashFile(Path.Combine(d,"verification.json"));if(expected=="valid")Verification.VerifyArtifacts(d);else Invalid(()=>Verification.VerifyArtifacts(d),expected);Assert.That(Data.HashFile(Path.Combine(d,"verification.json")),Is.EqualTo(before));break;
   }
   case "documentation":{
    p.Write("docs/index.md",input);if(row["target"] is {} target)p.Write("docs/"+Data.Text(target),"# Target\n");
    if(expected=="valid")Documentation.Check(p.Root);else Invalid(()=>Documentation.Check(p.Root),expected);break;
   }
   case "native":{
    Assert.That((await p.Build()).Success,Is.True);string before=p.OutputHashes();p.Write("docs/index.md","# Home {#home}\n"+input+"\n");var result=await p.Build();Assert.That(result.Success,Is.False);Assert.That(result.Diagnostics.Select(d=>d.Code),Does.Contain(expected));Assert.That(p.OutputHashes(),Is.EqualTo(before));break;
   }
   default:Assert.Fail("Unknown mutation area: "+area);break;
  }
 }
}
