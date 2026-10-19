using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiExternalLinks
{
 [Test]public void UnsafeReferenceMappingIsRejected(){Expect.Error("DOC_API_CONFIG",()=>EvoApiFixture.Extract("public class A{}",o=>o with{ReferenceLinks=new Dictionary<string,string>{{"T:A","javascript:alert(1)"}}}));}
 [Test]public async Task ExternalBuiltinReferenceCanResolve(){var p=new TestProject();p.Write("api.cs","/// <summary>Uses <see cref=\"string\"/>.</summary>\npublic class A{}");var options=new ApiOptions(["api.cs"],[typeof(object).Assembly.Location]){ReferenceLinks=new Dictionary<string,string>{{"T:System.String","https://learn.microsoft.com/dotnet/api/system.string"}}};p.Configure(c=>{c["strict"]=false;c["api"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(options,ConfigurationJson.Options));});var result=await p.Build();Assert.That(result.Success,Is.True,string.Join("\n",result.Diagnostics));Assert.That(p.ReadOutput("api/reference.html"),Does.Contain("https://learn.microsoft.com/dotnet/api/system.string"));}

}
