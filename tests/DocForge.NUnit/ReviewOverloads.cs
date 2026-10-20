using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ReviewOverloads
{
 [Test]public async Task ParameterlessCanonicalIdSurvivesOtherOverloads()
 {
  var p=new TestProject();p.Write("api.cs","namespace Sample;public class C { public void Run(){} public void Run(int value){} public void Run(int value,string text){} }");
  p.Configure(c=>{c["strict"]=false;c["api"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new ApiOptions(["api.cs"],[typeof(object).Assembly.Location]),ConfigurationJson.Options));});
  string[] ids=["M:Sample.C.Run","M:Sample.C.Run(System.Int32)","M:Sample.C.Run(System.Int32,System.String)"];
  p.Write("docs/index.md","# Home {#home}\n\n"+string.Join("\n\n",ids.Select(id=>"[Run](xref:dotnet:member:"+Uri.EscapeDataString(id)+")")));
  var result=await p.Build();Assert.That(result.Success,Is.True,string.Join("\n",result.Diagnostics));
  foreach(string id in ids)Assert.That(p.ReadOutput("index.html"),Does.Contain("api-"+RenderCache.HashText(id)[..24]));
  Assert.That(result.Diagnostics.Any(d=>d.Code=="DOC_LABEL_DUPLICATE"),Is.False);
  p.Write("docs/index.md","# Home {#home}\n\n[Group](xref:dotnet:overload:M:Sample.C.Run)");
  result=await p.Build();Assert.That(result.Success,Is.False);Assert.That(result.Diagnostics.Any(d=>d.Code=="DOC_REF_AMBIGUOUS"),Is.True);
 }
}
