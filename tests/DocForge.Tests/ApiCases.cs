using System.Text.Json.Nodes;
namespace DocForge.Tests;
public static class ApiCases
{
 public static void Register()
 {
  Suite.AddAsync("Roslyn distinguishes overloads and reports missing comments",["DOC-099","DOC-101"],async()=>{
   var p=new TestProject(); p.Write("code/Api.cs","namespace Sample; /// <summary>Service.</summary>\npublic class Service { /// <summary>Start integer.</summary>\n public void Start(int n) {} public void Start(string text) {} }");
   p.Configure(c=>c["api"]=new JsonObject { ["sources"]=new JsonArray("code/Api.cs"),["references"]=new JsonArray(typeof(object).Assembly.Location),["output"]="api/reference.md" });
   p.Configure(c=>c["strict"]=false);
   p.Write("docs/index.md","# Home {#home}\n\n[Start](xref:dotnet:member:M:Sample.Service.Start(System.Int32))");
   var result=await p.Build(); Expect.True(result.Success,string.Join("\n",result.Diagnostics)); Expect.True(result.Diagnostics.Any(d=>d.Code=="DOC_API_COMMENT_MISSING")); Expect.Contains("api/reference.html#api-",p.ReadOutput("index.html"));
   p.Write("docs/index.md","# Home {#home}\n\n[Start](xref:dotnet:member:M:Sample.Service.Start)"); result=await p.Build(); Expect.True(!result.Success); Expect.True(result.Diagnostics.Any(d=>d.Code=="DOC_REF_AMBIGUOUS"));
  });
  Suite.Add("XML documentation refuses external entities",["DOC-098","DOC-030"],()=>{
   var bag=new DiagnosticBag(); ApiDocumentation.Render(new("T:Bad","Bad","Bad","<!DOCTYPE x SYSTEM 'file:///secret'><member/>",new("api.cs",1,1)),bag); Expect.True(bag.Items.Any(d=>d.Code=="DOC_API_XML"));
  });
 }
}
