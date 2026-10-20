using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ParallelBuildCases
{
 [Test]public async Task SerialAndParallelColdWarmPublicationsAreIdentical(){
  var p=new TestProject();for(int i=0;i<64;i++)p.Write($"docs/page{i:000}.md",$"# Page {i}\n\n[Home](index.md)\n\n```cs\nclass C{i} {{ }}\n```\n");
  p.Write("docs/extra.rst","Extra\n=====\n\n.. note:: Native reST\n\n   Nested text.\n");
  var serial=await new BuildEngine{MaxDegreeOfParallelism=1}.BuildAsync(p.Load());Assert.That(serial.Success,Is.True);string expected=p.OutputHashes();
  Directory.Delete(Path.Combine(p.Root,".docforge"),true);var parallel=await new BuildEngine{MaxDegreeOfParallelism=4}.BuildAsync(p.Load());Assert.That(parallel.Success,Is.True);Assert.That(p.OutputHashes(),Is.EqualTo(expected));
  var warm=await new BuildEngine{MaxDegreeOfParallelism=4}.BuildAsync(p.Load());Assert.That(warm.CacheHits,Is.EqualTo(warm.Pages));Assert.That(p.OutputHashes(),Is.EqualTo(expected));
 }
 [Test]public async Task ParallelDiagnosticsAreStableAndFailurePreservesPublication(){var p=new TestProject();Assert.That((await p.Build()).Success,Is.True);string before=p.OutputHashes();for(int i=0;i<32;i++)p.Write($"docs/error{i:000}.md","# Broken\n\n[missing](absent.md)\n");var serial=await new BuildEngine{MaxDegreeOfParallelism=1}.BuildAsync(p.Load());var parallel=await new BuildEngine{MaxDegreeOfParallelism=4}.BuildAsync(p.Load());Assert.That(parallel.Success,Is.False);Assert.That(parallel.Diagnostics,Is.EqualTo(serial.Diagnostics));Assert.That(p.OutputHashes(),Is.EqualTo(before));}
 [Test]public void InvalidWorkerCountFailsBeforePublication(){var p=new TestProject();Assert.ThrowsAsync<ArgumentOutOfRangeException>(()=>new BuildEngine{MaxDegreeOfParallelism=0}.BuildAsync(p.Load()));Assert.That(Directory.Exists(p.Output),Is.False);}
}
