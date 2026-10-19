using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CliIoCoverage
{
 [Test]public void WritingMetadataOverDirectoryIsOperational(){var p=new TestProject();var result=CliCapture.Run("capabilities","--output",p.Root,"--diagnostics","json");Assert.That(result.Exit,Is.EqualTo(2));Assert.That(result.Output,Does.Contain("DOC_IO"));using var json=System.Text.Json.JsonDocument.Parse(result.Output);Assert.That(json.RootElement.GetProperty("outcome").GetString(),Is.EqualTo("operational-failure"));}

}
