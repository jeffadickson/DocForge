using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CliApplicability
{
 [TestCase("build","--host","0.0.0.0")][TestCase("init","--config","x.json")][TestCase("serve","--wheelhouse","x")][TestCase("assess","--port","8080")]
 public void IgnoredFlagsFail(string command,string option,string value){Expect.Error("DOC_CLI_APPLICABILITY",()=>CommandLine.Parse([command,option,value]));}
 [Test]public void ArgumentsRemainLiteral(){var c=CommandLine.Parse(["build","--config","docs & scripts/$config.json"]);Assert.That(c.Get("config"),Is.EqualTo("docs & scripts/$config.json"));}

}
