namespace DocForge.Tests;
public static class ComponentCases
{
 public static void Register()
 {
  Suite.AddAsync("pinned component export resolves local links without identity leakage",["DOC-022","DOC-075"],async()=>{
   var p=new TestProject();p.Write("component/index.md","# Component {#home}\n\n[Guide](guide.md)");p.Write("component/guide.md","# Component guide\n\n[Back](xref:std:label:home)");
   string root=Path.Combine(p.Root,"component"),digest=ComponentSources.Digest(root,Directory.EnumerateFiles(root).Select(path=>new KeyValuePair<string,byte[]>(path,File.ReadAllBytes(path))));
   p.Configure(c=>c["components"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new ComponentInput("component","library","https://example.test/repo","0123456789abcdef",digest,"library","1","en")},ConfigurationJson.Options)));
   var result=await p.Build();Expect.True(result.Success,string.Join("\n",result.Diagnostics));Expect.Contains("/library/guide.html",p.ReadOutput("library/index.html"));Expect.Contains("/library/index.html#home",p.ReadOutput("library/guide.html"));Expect.Contains("/index.html#home",p.ReadOutput("guide.html"));
   p.Write("component/guide.md","# Modified");await Expect.ErrorAsync("DOC_INPUT_HASH",()=>p.Build());
  });
 }
}
