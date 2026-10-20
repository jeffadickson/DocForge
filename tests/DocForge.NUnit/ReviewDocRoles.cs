using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ReviewDocRoles
{
 [Test]public async Task NestedAndIncludedRolesUseTheContainingDocument()
 {
  var p=new TestProject();p.Write("docs/guide/install.rst","Install\n=======\n\n:doc:`usage`\n\n:doc:`Parent <../intro.md>`\n\n:doc:`Root </intro>`\n\n:doc:`Suffix <usage.rst>`\n\n.. include:: parts/links.txt");
  p.Write("docs/guide/usage.rst","Usage\n=====");p.Write("docs/intro.md","# Intro");p.Write("docs/guide/parts/links.txt",":doc:`usage`");
  p.Configure(c=>{c["entry"]="guide/install.rst";c.Remove("navigation");});
  var result=await p.Build();Assert.That(result.Success,Is.True,string.Join("\n",result.Diagnostics));
  string html=p.ReadOutput("guide/install.html");Assert.That(html,Does.Contain("/guide/usage.html"));Assert.That(html,Does.Contain("/intro.html"));Assert.That(html,Does.Contain(">Parent</a>"));
 }
 [Test]public void TraversalCannotLeaveMainOrComponentDocset()
 {
  Assert.That(()=>RstDocTargets.Normalize("../../escape","guide/install.rst"),Throws.TypeOf<DocForgeException>());
  Assert.That(()=>RstDocTargets.Normalize("../../escape","library/guide/install.rst","library"),Throws.TypeOf<DocForgeException>());
  Assert.That(RstDocTargets.Normalize("/intro","library/guide/install.rst","library"),Is.EqualTo("library/intro"));
 }
}
