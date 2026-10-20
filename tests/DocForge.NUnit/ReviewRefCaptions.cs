using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ReviewRefCaptions
{
 [Test]public async Task ImplicitCaptionsFollowTargetTitlesAndExplicitCaptionsStayAuthored()
 {
  var p=new TestProject();File.Delete(Path.Combine(p.Root,"docs/index.md"));
  p.Write("docs/index.rst",".. _home:\n\nHome\n====\n\n:ref:`install-linux`\n\n:ref:`installation guide <install-linux>`");
  p.Write("docs/guide/setup.rst",".. _install-linux:\n\nInstall on Linux\n================");
  p.Configure(c=>{c["entry"]="index.rst";c.Remove("navigation");});
  Assert.That((await p.Build()).Success,Is.True);string html=p.ReadOutput("index.html");
  Assert.That(html,Does.Contain(">Install on Linux</a>"));Assert.That(html,Does.Contain(">installation guide</a>"));
  p.Write("docs/guide/setup.rst",".. _install-linux:\n\nInstall on Unix\n===============");
  Assert.That((await p.Build()).Success,Is.True);html=p.ReadOutput("index.html");Assert.That(html,Does.Contain(">Install on Unix</a>"));Assert.That(html,Does.Not.Contain(">Install on Linux</a>"));
  string warm=p.OutputHashes();Directory.Delete(p.Load().CacheRoot,true);Assert.That((await p.Build()).Success,Is.True);Assert.That(p.OutputHashes(),Is.EqualTo(warm));
 }
}
