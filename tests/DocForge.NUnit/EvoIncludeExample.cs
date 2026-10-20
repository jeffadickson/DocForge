using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoIncludeExample
{
 [Test]public async Task SelectedContentMatchesWarmAndCleanPublication(){var p=new TestProject();File.Delete(Path.Combine(p.Root,"docs/guide.md"));File.Delete(Path.Combine(p.Root,"docs/index.md"));p.Write("docs/index.rst",".. _home:\n\nSelection\n=========\n\n.. include:: part.txt\n   :start-line: 1\n   :end-line: 2\n\n.. literalinclude:: part.txt\n   :start-after: BEGIN\n   :end-before: END\n   :dedent: 4\n");p.Write("docs/part.txt","hidden\nvisible\nBEGIN\n    sample\nEND\n");p.Configure(c=>{c["entry"]="index.rst";c["navigation"]=new System.Text.Json.Nodes.JsonArray(new System.Text.Json.Nodes.JsonObject{["page"]="index.rst"});});Assert.That((await p.Build()).Success,Is.True);string html=p.ReadOutput("index.html");Assert.That(html,Does.Contain("visible"));Assert.That(html,Does.Not.Contain("hidden"));string clean=p.OutputHashes();Assert.That((await p.Build()).Success,Is.True);Assert.That(p.OutputHashes(),Is.EqualTo(clean));}
}
