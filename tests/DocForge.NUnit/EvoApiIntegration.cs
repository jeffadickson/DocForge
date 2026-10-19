using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiIntegration
{
 [Test]public async Task ExpandedApiContractPublishesDeterministically(){var p=new TestProject();p.Write("api.cs","namespace PublicApi { /// <summary>Base.</summary>\npublic class Base{ /// <summary>Contract.</summary><param name=\"value\">Input.</param>\n public virtual void Run(int value){} } /// <summary>Derived.</summary>\npublic class Derived:Base{ /// <inheritdoc/>\n public override void Run(int item){} } }");var options=new ApiOptions(["api.cs"],[typeof(object).Assembly.Location]){ExpandInheritdoc=true,Namespaces=["PublicApi"],DefineConstants=["FEATURE"]};p.Configure(c=>c["api"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(options,ConfigurationJson.Options)));var result=await p.Build();Assert.That(result.Success,Is.True,string.Join("\n",result.Diagnostics));Assert.That(p.ReadOutput("api/reference.html"),Does.Contain("Contract."));Assert.That(p.ReadOutput("_docforge/api.json"),Does.Contain("item"));string warm=p.OutputHashes();Directory.Delete(p.Load().CacheRoot,true);Assert.That((await p.Build()).Success,Is.True);Assert.That(p.OutputHashes(),Is.EqualTo(warm));}

}
