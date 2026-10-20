using NUnit.Framework;
using DocForge.Tests;
using System.Collections.Concurrent;
namespace DocForge.NUnitTests;
public sealed class ReviewWatcher
{
 [Test] public async Task MissingSourceRecoversWithoutRestart()
 {
  var p=new TestProject();Assert.That((await p.Build()).Success,Is.True);using var cancel=new CancellationTokenSource(TimeSpan.FromSeconds(45));
  using var watch=new PreviewWatch(p.Load());var results=new ConcurrentQueue<BuildResult>();
  var task=watch.RunAsync(p.Load(),new(_=>{},(r,_)=>results.Enqueue(r),_=>{}),_=>{},cancel.Token);
  try {
   p.Configure(c=>c["source"]="missing");
   await Until(()=>results.Any(r=>!r.Success));
   await Task.Delay(300);int failures=results.Count;
   p.Write("_site/unrelated.txt","not an input");p.Write(".docforge/cache/unrelated.txt","not an input");
   await Task.Delay(500);Assert.That(results.Count,Is.EqualTo(failures),"Missing-root watches must ignore generated output/cache.");
   p.Write("missing/index.md","# Home {#home}\n\n[Guide](guide.md)");p.Write("missing/guide.md","# Guide");
   await Until(()=>results.Any(r=>r.Success));
   Assert.That(p.ReadOutput("index.html"),Does.Contain("Home"));
   int successes=results.Count;Directory.Delete(Path.Combine(p.Root,"missing"),true);
   await Until(()=>results.Count>successes && !results.Last().Success);
   p.Write("missing/index.md","# Recreated {#home}");p.Write("missing/guide.md","# Guide");
   await Until(()=>results.Last().Success);
   Assert.That(p.ReadOutput("index.html"),Does.Contain("Recreated"));
   int previous=results.Count;Directory.Move(Path.Combine(p.Root,"missing"),Path.Combine(p.Root,"retired"));
   p.Write("missing/index.md","# Fast replacement {#home}");p.Write("missing/guide.md","# Guide");
   await Until(()=>results.Count>previous&&results.Last().Success);
   Assert.That(p.ReadOutput("index.html"),Does.Contain("Fast replacement"));
  } finally {cancel.Cancel();try{await task;}catch(OperationCanceledException){}}
 }
 private static async Task Until(Func<bool> condition){for(int n=0;n<150;n++){if(condition())return;await Task.Delay(100);}Assert.Fail("Preview did not recover in time.");}
}
