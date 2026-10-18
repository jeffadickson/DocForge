using System.Text.Json.Nodes;
namespace DocForge.Tests;
public static class AdvancedCacheCases
{
 public static void Register()
 {
  Suite.AddAsync("API source edits invalidate generated pages and narrative consumers",["DOC-061","DOC-062"],async()=>{
   var p=new TestProject();p.Write("code/A.cs","namespace Sample; /// <summary>Before.</summary>\npublic class A {}");
   p.Configure(c=>{c["strict"]=false;c["api"]=new JsonObject {["sources"]=new JsonArray("code/A.cs"),["references"]=new JsonArray(typeof(object).Assembly.Location)};});p.Write("docs/index.md","# Home {#home}\n\n[API](xref:dotnet:member:T:Sample.A)");Expect.True((await p.Build()).Success);Expect.True((await p.Build()).CacheHits>0);
   p.Write("code/A.cs","namespace Sample; /// <summary>After.</summary>\npublic class A {}");var result=await p.Build();Expect.True(result.Success);Expect.Contains("After.",p.ReadOutput("api/reference.html"));string warm=p.OutputHashes();
   Directory.Delete(p.Load().CacheRoot,true);Expect.True((await p.Build()).Success);Expect.Equal(warm,p.OutputHashes());
  });
 }
}
