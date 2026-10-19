using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiReferences
{
 [Test]public void CorruptMetadataHasItsOwnSourceDiagnostic(){var p=new TestProject();p.Write("api.cs","public class A{}");p.Write("broken.dll","broken");p.Configure(c=>c["api"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new ApiOptions(["api.cs"],[typeof(object).Assembly.Location,"broken.dll"]),ConfigurationJson.Options)));var build=p.Load();var d=new DiagnosticBag();ApiExtractor.Extract(build,InputSnapshot.Capture(build),d,CancellationToken.None);Assert.That(d.Items.Any(x=>x.Code=="DOC_API_REFERENCE" && x.Source?.Path=="broken.dll"),Is.True);}

}
