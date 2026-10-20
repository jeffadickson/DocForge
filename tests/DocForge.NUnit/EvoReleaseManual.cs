using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoReleaseManual
{
 static TestProject Fixture(){var p=new TestProject();Directory.Delete(Path.Combine(p.Root,"docs"),true);string root=Path.Combine(Suite.Root,"examples/release-manual");foreach(string file in Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories)){string target=Path.Combine(p.Root,Path.GetRelativePath(root,file));Directory.CreateDirectory(Path.GetDirectoryName(target)!);File.Copy(file,target,true);}return p;}
 [Test]public async Task ReleaseExampleBuildsHtmlPrintAndEpub(){var p=Fixture();var result=await p.Build();Assert.That(result.Success,Is.True,string.Join("\n",result.Diagnostics));Assert.That(result.Pages,Is.EqualTo(2));Assert.That(p.ReadOutput("index.html"),Does.Contain("DocForge builds this manual"));Assert.That(File.Exists(Path.Combine(p.Output,"_docforge/book/manual.epub")),Is.True);Assert.That(p.ReadOutput("_docforge/book/print.html"),Does.Contain("example-code"));}
 [Test]public async Task ReleaseExampleMatchesWarmAndCleanBuilds(){var p=Fixture();Assert.That((await p.Build()).Success,Is.True);string clean=p.OutputHashes();Assert.That((await p.Build()).Success,Is.True);Assert.That(p.OutputHashes(),Is.EqualTo(clean));Directory.Delete(p.Load().CacheRoot,true);Assert.That((await p.Build()).Success,Is.True);Assert.That(p.OutputHashes(),Is.EqualTo(clean));}
}
