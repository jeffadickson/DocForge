using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoProjectReplacements
{
 [Test]public void ProjectReplacementDoesNotRequireRuntimeExtension(){var d=new DiagnosticBag();var config=new BuildConfig{Replacements=new Dictionary<string,string>{{":cry:","😢"},{"product","DocForge"}}};var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst","|product| |:cry:|"),d,config);Assert.That(page.Text,Does.Contain("DocForge 😢"));Assert.That(d.Items,Is.Empty);}
 [Test]public void InvalidReplacementNamesFailConfiguration(){var p=new TestProject();p.Configure(c=>c["replacements"]=new System.Text.Json.Nodes.JsonObject{["bad|name"]="value"});Expect.Error("DOC_CONFIG_REPLACEMENTS",()=>p.Load());}
}
