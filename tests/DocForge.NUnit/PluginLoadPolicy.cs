using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class PluginLoadPolicy
{
 [Test]public void InvalidAssemblyIsContentFailure(){var p=new TestProject();p.Write("plugin.dll","not an assembly");p.Configure(c=>c["plugins"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new PluginOptions("plugin.dll","Bad",[])},ConfigurationJson.Options)));var b=p.Load();Expect.Error("DOC_PLUGIN_LOAD",()=>ManagedPlugins.Load(b,InputSnapshot.Capture(b)));}
 [Test]public void NonPluginTypeFailsContract(){var p=new TestProject();p.Configure(c=>c["plugins"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new PluginOptions(typeof(TestProject).Assembly.Location,typeof(TestProject).FullName!,[])},ConfigurationJson.Options)));var b=p.Load();Expect.Error("DOC_PLUGIN_TYPE",()=>ManagedPlugins.Load(b,InputSnapshot.Capture(b)));}

}
