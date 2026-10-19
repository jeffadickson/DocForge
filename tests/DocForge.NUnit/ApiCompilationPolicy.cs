using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ApiCompilationPolicy
{
 [Test]public async Task InvalidSourcePreservesPublishedSite(){var p=new TestProject();Assert.That((await p.Build()).Success,Is.True);string before=p.OutputHashes();p.Write("api.cs","public class Broken { public UnknownThing Value; }");p.Configure(c=>c["api"]=new System.Text.Json.Nodes.JsonObject{["sources"]=new System.Text.Json.Nodes.JsonArray("api.cs"),["references"]=new System.Text.Json.Nodes.JsonArray(typeof(object).Assembly.Location)});var result=await p.Build();Assert.That(result.Success,Is.False);Assert.That(result.Diagnostics.Any(x=>x.Code=="DOC_API_COMPILATION" && x.Source?.Path=="api.cs"),Is.True);Assert.That(p.OutputHashes(),Is.EqualTo(before));}

}
