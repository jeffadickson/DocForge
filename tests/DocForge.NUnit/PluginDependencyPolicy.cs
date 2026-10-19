using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class PluginDependencyPolicy
{
 [Test]public async Task DeclaredPluginInputChangesInvalidatePages(){var p=new TestProject();p.Write("extra.txt","Before");p.Configure(c=>c["plugins"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new PluginOptions(typeof(ReadInputPlugin).Assembly.Location,typeof(ReadInputPlugin).FullName!,["extra.txt"])},ConfigurationJson.Options)));Assert.That((await p.Build()).Success,Is.True);Assert.That((await p.Build()).CacheHits,Is.GreaterThan(0));p.Write("extra.txt","After");var result=await p.Build();Assert.That(result.Success,Is.True);Assert.That(result.CacheHits,Is.Zero);Assert.That(p.ReadOutput("_docforge/symbols.json"),Does.Contain("After"));}
}
public sealed class ReadInputPlugin:IDocForgePlugin
{
 public int ContractVersion=>1;public string Name=>"input";public int Order=>0;public bool CompleteDependencies=>true;
 public void Transform(PluginContext c){string text=c.ReadDependency("extra.txt");if(c.Page.RelativePath=="index.md")c.Page.LocalSymbols.Add(new("sample","value","extra","",text,new(c.Page.RelativePath,1,1)));}

}
