using System.Text.Json.Nodes;
namespace DocForge.Tests;
public static class BridgeCases
{
 public static void Register()
 {
  Suite.AddAsync("pinned Sphinx builds separately and strict failure preserves publication",["DOC-082","DOC-090","DOC-110"],async()=>{
   if(Environment.GetEnvironmentVariable("DOCFORGE_BRIDGE_TESTS")!="1")throw new SkipCaseException("Optional Python/Sphinx integration requires DOCFORGE_BRIDGE_TESTS=1.");
   string executable=Path.Combine(Suite.Root,"build","sphinx-venv",OperatingSystem.IsWindows()?"Scripts/python.exe":"bin/python");
   string wheels=Path.Combine(Suite.Root,"build","sphinx-wheels");
   if(!File.Exists(executable) || !Directory.Exists(wheels))throw new SkipCaseException("Explicit prepared Sphinx environment and wheel artifacts are unavailable.");
   var p=new TestProject(); p.Write("docs/conf.py","project='Bridge fixture'\nextensions=[]\n"); p.Write("docs/index.rst","Bridge\n======\n\nHello.");
   File.Delete(Path.Combine(p.Root,"docs/index.md")); File.Delete(Path.Combine(p.Root,"docs/guide.md"));
   p.Configure(c=>{ c["mode"]="sphinx"; foreach(string key in new[]{"entry","navigation","basePath"})c.Remove(key); c["python"]=new JsonObject { ["enabled"]=true,["executable"]=executable,["environmentLock"]="python.lock.json",["timeoutSeconds"]=900 }; });
   var build=p.Load(); await PythonEnvironment.CreateAsync(build,wheels,CancellationToken.None); var result=await p.Build();
   Expect.True(result.Success,string.Join("\n",result.Diagnostics)); Expect.True(File.Exists(Path.Combine(p.Output,"_docforge","bridge.json"))); string previous=p.OutputHashes();
   p.Write("docs/index.rst","Bridge\n======\n\n:ref:`does-not-exist`"); p.Configure(c=>c["strict"]=true); result=await p.Build();
   Expect.True(!result.Success); Expect.True(result.RawExitCode!=0); Expect.Equal(previous,p.OutputHashes());
  });
 }
}
