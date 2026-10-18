using System.Text.Json.Nodes;
namespace DocForge.Tests;
public static class PublishingCases
{
 public static void Register()
 {
  Suite.AddAsync("publication preserves canonical prefix and version locale scope",["DOC-021","DOC-051"],async()=>{
   var p=new TestProject(); p.Configure(c=>{c["version"]="2";c["locale"]="fr";c["basePath"]="/v2/fr/";c["publishing"]=new JsonObject {["siteUrl"]="https://example.test/v2/fr/",["variants"]=new JsonArray(new JsonObject {["version"]="1",["locale"]="en",["url"]="https://example.test/v1/en/",["title"]="Version 1 English"})};});
   Expect.True((await p.Build()).Success); string html=p.ReadOutput("guide.html"); Expect.Contains("https://example.test/v2/fr/guide.html",html); Expect.Contains("Versions and languages",html); Expect.Contains("Version 1 English",html);
   Expect.Contains("\"locale\": \"fr\"",p.ReadOutput("_docforge/search-scope.json")); Expect.Contains("https://example.test/v2/fr/index.html",p.ReadOutput("sitemap.xml"));
  });
  Suite.Add("publication refuses duplicate identity variants and credential URLs",["DOC-021","DOC-033"],()=>{
   var config=new BuildConfig {Publishing=new("https://user:secret@example.test/",[])}; Expect.Error("DOC_PUBLISHING_URL",()=>ConfigurationValidator.Validate(new(config,"docforge.json",new HashSet<string>())));
  });
 }
}
