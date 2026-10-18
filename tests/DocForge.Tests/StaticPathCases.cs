namespace DocForge.Tests;
public static class StaticPathCases
{
 public static void Register()
 {
  Suite.Add("preview rejects traversal malformed escapes and private markers",["DOC-040","DOC-124"],()=>{
   foreach(string value in new[]{"/manual/%2e%2e/secret","/manual/.docforge-output.json","/manual/%00bad","/manual/%zz","/other/index.html","/manual/a%5cb"})Expect.Equal<string?>(null,StaticPaths.RequestFile(value,"/manual/"));
   Expect.Equal("café.html",StaticPaths.RequestFile("/manual/caf%C3%A9.html","/manual/"));Expect.Equal("index.html",StaticPaths.RequestFile("/manual/","/manual/"));
  });
  Suite.Add("base path rejects encoded traversal and controls",["DOC-025","DOC-030"],()=>{
   var p=new TestProject();foreach(string prefix in new[]{"/%2e%2e/","/bad%00/","/bad%5c/","/bad%zz/"}){p.Configure(c=>c["basePath"]=prefix);Expect.Error("DOC_CONFIG_BASEPATH",()=>PathRules.ValidateRoots(p.Load()));}
  });
 }
}
