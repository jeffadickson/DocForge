using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class HardeningLeaseCases
{
 static Task<ProcessResult> Prepare(string directory)=>ProcessRunner.Dotnet(Suite.Root,"msbuild","build.proj","-t:Prepare","-m:1","-nr:false","-p:Jobs=1","-p:ArtifactDir="+directory);
 [Test]public async Task SuccessfulBuildReleasesLease(){var p=new TestProject();string d=Path.Combine(p.Root,"run");var first=await Prepare(d);Assert.That(first.ExitCode,Is.Zero,first.Output+first.Error);var next=await Prepare(d);Assert.That(next.ExitCode,Is.Zero,next.Output+next.Error);}
 [Test]public async Task OwnedDirectoryFailsBeforeWork(){var p=new TestProject();string d=Path.Combine(p.Root,"run");Directory.CreateDirectory(d);using var owner=new FileStream(Path.Combine(d,".docforge-run.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);var result=await Prepare(d);Assert.That(result.ExitCode,Is.Not.Zero);Assert.That(File.Exists(Path.Combine(d,"compile.binlog")),Is.False);}
 [Test]public async Task ExistingCaptureIsNeverOverwritten(){var p=new TestProject();p.Write("run/inputs.json","original");string d=Path.Combine(p.Root,"run");var result=await Prepare(d);Assert.That(result.ExitCode,Is.Not.Zero);Assert.That(File.ReadAllText(Path.Combine(d,"inputs.json")),Is.EqualTo("original"));}
 [Test]public async Task ExistingCompilerLogIsPreserved(){var p=new TestProject();p.Write("run/compile.binlog","original");var result=await Prepare(Path.Combine(p.Root,"run"));Assert.That(result.ExitCode,Is.Not.Zero);Assert.That(File.ReadAllText(Path.Combine(p.Root,"run/compile.binlog")),Is.EqualTo("original"));}
 [Test]public async Task OtherDirectoryIsIndependent(){var p=new TestProject();Directory.CreateDirectory(Path.Combine(p.Root,"held"));using var owner=new FileStream(Path.Combine(p.Root,"held/.docforge-run.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);var result=await Prepare(Path.Combine(p.Root,"other"));Assert.That(result.ExitCode,Is.Zero,result.Output+result.Error);}
}
