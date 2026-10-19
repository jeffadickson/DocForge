using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiMetadataExport
{
 [Test]public async Task ApiMetadataKeepsCanonicalGenericIds(){var p=new TestProject();p.Write("api.cs","/// <summary>Generic.</summary>\npublic class Box<T>{}");p.Configure(c=>c["api"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new ApiOptions(["api.cs"],[typeof(object).Assembly.Location]),ConfigurationJson.Options)));Assert.That((await p.Build()).Success,Is.True);string json=p.ReadOutput("_docforge/api.json");Assert.That(json,Does.Contain("T:Box"));Assert.That(json,Does.Contain("api.cs"));Assert.That(json,Does.Not.Contain(p.Root));}

}
