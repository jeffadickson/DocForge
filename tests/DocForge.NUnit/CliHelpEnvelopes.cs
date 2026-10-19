using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CliHelpEnvelopes
{
 [TestCase("--help")][TestCase("--version")]public void MetadataCommandsEmitOneEnvelope(string arg){var result=CliCapture.Run(arg,"--diagnostics","json");Assert.That(result.Exit,Is.Zero);using var json=System.Text.Json.JsonDocument.Parse(result.Output);Assert.That(json.RootElement.GetProperty("schemaVersion").GetInt32(),Is.EqualTo(1));Assert.That(result.Error,Is.Empty);}

}
