namespace DocForge.Tests;
public sealed class SamplePlugin : IDocForgePlugin
{
 public int ContractVersion=>1; public string Name=>"sample"; public int Order=>10; public bool CompleteDependencies=>false;
 public void Transform(PluginContext context) { context.Page.LocalSymbols.Add(new("sample","page","home","",context.Page.Title,new(context.Page.RelativePath,1,1))); }
}
public sealed class FuturePlugin : IDocForgePlugin
{
 public int ContractVersion=>99; public string Name=>"future"; public int Order=>0; public bool CompleteDependencies=>true;
 public void Transform(PluginContext context)=>throw new InvalidOperationException("Must never transform.");
}
public static class PluginCases
{
 public static void Register()
 {
  Suite.AddAsync("managed plugin symbols participate in resolution and disable cache",["DOC-103","DOC-104"],async()=>{
   var p=new TestProject(); p.Write("docs/index.md","# Home {#home}\n\n[home](xref:sample:page:home)"); File.Delete(Path.Combine(p.Root,"docs/guide.md")); p.Configure(c=>c.Remove("navigation"));
   p.Configure(c=>c["plugins"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new PluginOptions(typeof(SamplePlugin).Assembly.Location,typeof(SamplePlugin).FullName!,[])},ConfigurationJson.Options)));
   Expect.True((await p.Build()).Success); Expect.Equal(0,(await p.Build()).CacheHits);
  });
  Suite.AddAsync("future plugin contract fails before transform",["DOC-103","DOC-111"],async()=>{
   var p=new TestProject(); p.Configure(c=>c["plugins"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new PluginOptions(typeof(FuturePlugin).Assembly.Location,typeof(FuturePlugin).FullName!,[])},ConfigurationJson.Options)));
   await Expect.ErrorAsync("DOC_EXTENSION_VERSION",()=>p.Build());
  });
 }
}
