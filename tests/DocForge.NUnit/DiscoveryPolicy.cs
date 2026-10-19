using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class DiscoveryPolicy
{
 [Test]public void ThemeReadmeIsNotADocument(){var p=new TestProject();p.Write("docs/theme/README.md","# Theme instructions");p.Configure(c=>c["theme"]=new System.Text.Json.Nodes.JsonObject{["path"]="docs/theme"});var b=p.Load();Assert.That(SourceDiscovery.IsDocument(Path.Combine(b.SourceRoot,"theme/README.md"),b),Is.False);Assert.That(SourceDiscovery.IsDocument(Path.Combine(b.SourceRoot,"index.md"),b),Is.True);}
 [TestCase("guide.md","**/*.md",true)][TestCase("a/b.md","*.md",false)][TestCase("a/b.md","a/?.md",true)]public void ExcludePatternsHavePortableScope(string path,string pattern,bool expected){Assert.That(SourceDiscovery.Matches(path,pattern),Is.EqualTo(expected));}

}
