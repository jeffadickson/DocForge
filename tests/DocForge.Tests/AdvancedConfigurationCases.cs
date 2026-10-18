using System.Text.Json.Nodes;
namespace DocForge.Tests;
public static class AdvancedConfigurationCases
{
 public static void Register()
 {
  Suite.Add("advanced configuration rejects null contracts before parsing",["DOC-041","DOC-033"],()=>{
   foreach(string key in new[]{"plugins","components","inventories"}){var p=new TestProject();p.Configure(c=>c[key]=null);try{_ = p.Load();throw new InvalidOperationException("Expected configuration rejection.");}catch(DocForgeException e){Expect.True(e.Diagnostic.Code.StartsWith("DOC_",StringComparison.Ordinal));}}
  });
  Suite.Add("bridge rejects advanced native settings before execution",["DOC-087","DOC-088"],()=>{
   var p=new TestProject();p.Configure(c=>{c["mode"]="sphinx";c.Remove("navigation");c["python"]=new JsonObject {["enabled"]=true,["executable"]="absent",["environmentLock"]="absent",["timeoutSeconds"]=1};c["book"]=new JsonObject {["title"]="Book",["chapters"]=new JsonArray("index.md")};});Expect.Error("DOC_CONFIG_APPLICABILITY",()=>p.Load());
  });
 }
}
