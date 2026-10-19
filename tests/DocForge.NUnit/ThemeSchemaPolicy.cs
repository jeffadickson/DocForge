using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ThemeSchemaPolicy
{
 [TestCase("{\"schemaVersion\":1,\"engineContract\":1,\"template\":null}","DOC_THEME_MANIFEST")]
 [TestCase("{\"schemaVersion\":1,\"engineContract\":2}","DOC_THEME_VERSION")]
 public void BrokenManifestIsContentFailure(string manifest,string code){var p=new TestProject();p.Write("theme/docforge-theme.json",manifest);p.Configure(c=>c["theme"]=new System.Text.Json.Nodes.JsonObject{["path"]="theme"});var b=p.Load();Expect.Error(code,()=>ThemePackage.Load(b,InputSnapshot.Capture(b)));}

}
