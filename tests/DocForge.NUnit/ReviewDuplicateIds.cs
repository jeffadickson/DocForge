using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ReviewDuplicateIds
{
 [TestCase(false)][TestCase(true)]public async Task RawAndSemanticCollisionsHaveStructuredErrors(bool glossary){
  var p=new TestProject();Assert.That((await p.Build()).Success,Is.True);string before=p.OutputHashes();
  if(glossary){p.Write("docs/index.rst","Manual\n======\n\n.. glossary::\n\n   A!\n      First.\n\n   A?\n      Second.");p.Configure(c=>c["entry"]="index.rst");}else p.Write("docs/index.md","# Home\n\n<div id='same'>First</div><span id='same'>Second</span>");
  var result=await p.Build();Assert.That(result.Success,Is.False);Assert.That(result.Diagnostics.Any(d=>d.Code=="DOC_HTML_ID_DUPLICATE" && d.Source is not null),Is.True);Assert.That(p.OutputHashes(),Is.EqualTo(before));
 }
}
