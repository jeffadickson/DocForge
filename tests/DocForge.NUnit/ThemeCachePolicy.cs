using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ThemeCachePolicy
{
 [Test]public async Task ThemeTemplateChangeInvalidatesEveryRenderedPage(){var p=new TestProject();p.Write("theme/docforge-theme.json","{\"schemaVersion\":1,\"engineContract\":1}");p.Write("theme/page.html","<title>{{title}}</title>{{content}}");p.Write("theme/style.css","body{color:black}");p.Configure(c=>c["theme"]=new System.Text.Json.Nodes.JsonObject{["path"]="theme"});Assert.That((await p.Build()).Success,Is.True);Assert.That((await p.Build()).CacheHits,Is.GreaterThan(0));p.Write("theme/page.html","<header>New theme</header>{{content}}");var result=await p.Build();Assert.That(result.Success,Is.True);Assert.That(result.CacheHits,Is.Zero);string warm=p.OutputHashes();Directory.Delete(p.Load().CacheRoot,true);Assert.That((await p.Build()).Success,Is.True);Assert.That(p.OutputHashes(),Is.EqualTo(warm));}

}
