using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CliBuildCoverage
{
 [Test]public void BuildsExposePageCountsAndCacheHits(){var p=new TestProject();var first=CliCapture.Run("build","--config",p.ConfigPath,"--diagnostics","json");Assert.That(first.Exit,Is.Zero,first.Output);var second=CliCapture.Run("build","--config",p.ConfigPath,"--diagnostics","json");Assert.That(second.Exit,Is.Zero);using var json=System.Text.Json.JsonDocument.Parse(second.Output);Assert.That(json.RootElement.GetProperty("pages").GetInt32(),Is.EqualTo(2));Assert.That(json.RootElement.GetProperty("cacheHits").GetInt32(),Is.GreaterThan(0));}

}
