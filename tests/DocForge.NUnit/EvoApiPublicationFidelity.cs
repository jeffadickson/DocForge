using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiPublicationFidelity
{
 [Test]public async Task PublishedApiRetainsDeprecationAndCodeBlocks(){var p=new TestProject();p.Write("api.cs","using System;\n/// <summary><para>Legacy contract.</para></summary><example><code>Run();</code></example>\n[Obsolete(\"Use Replacement\")]public class Legacy{}");p.Configure(c=>{c["strict"]=false;c["api"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new ApiOptions(["api.cs"],[typeof(object).Assembly.Location]),ConfigurationJson.Options));});Assert.That((await p.Build()).Success,Is.True);Assert.That(p.ReadOutput("api/reference.html"),Does.Contain("Use Replacement"));Assert.That(p.ReadOutput("api/reference.html"),Does.Contain("<pre><code>Run();</code></pre>"));Assert.That(p.ReadOutput("_docforge/api.json"),Does.Contain("deprecation"));}
}
