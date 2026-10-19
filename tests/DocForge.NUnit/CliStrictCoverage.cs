using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CliStrictCoverage
{
 [Test]public void MissingReferencesReturnContentExit(){var p=new TestProject();p.Write("docs/index.md","# Home {#home}\n\n[Missing](xref:std:label:absent)");var result=CliCapture.Run("build","--config",p.ConfigPath,"--strict","--diagnostics","json");Assert.That(result.Exit,Is.EqualTo(1));Assert.That(result.Output,Does.Contain("DOC_REF_MISSING"));using var json=System.Text.Json.JsonDocument.Parse(result.Output);Assert.That(json.RootElement.GetProperty("outcome").GetString(),Is.EqualTo("content-failure"));}

}
