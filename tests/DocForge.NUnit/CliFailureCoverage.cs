using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CliFailureCoverage
{
 [TestCase(new[]{"nonesuch"},"DOC_CLI_COMMAND")][TestCase(new[]{"build","--bad"},"DOC_CLI_OPTION")]
 public void CliFailuresAreStructured(string[] arguments,string code){var previousOut=Console.Out;var previousError=Console.Error;using var output=new StringWriter();using var error=new StringWriter();try{Console.SetOut(output);Console.SetError(error);int exit=DocForge.Cli.App.Main([..arguments,"--diagnostics","json"]);Assert.That(exit,Is.EqualTo(1));Assert.That(output.ToString(),Does.Contain(code));Assert.That(System.Text.Json.JsonDocument.Parse(output.ToString()).RootElement.GetProperty("outcome").GetString(),Is.EqualTo("content-failure"));}finally{Console.SetOut(previousOut);Console.SetError(previousError);}}

}
