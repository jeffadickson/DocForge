using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class OverlappingInputs
{
 [Test]public void RepeatedRootsCaptureOnePayload(){var p=new TestProject();p.Write("docs/large.txt",new string('a',3*1024*1024));p.Configure(c=>c["includeRoots"]=new System.Text.Json.Nodes.JsonArray(Enumerable.Range(0,100).Select(_=>(System.Text.Json.Nodes.JsonNode?)System.Text.Json.Nodes.JsonValue.Create("docs")).ToArray()));var b=p.Load();var snapshot=InputSnapshot.Capture(b);Assert.That(snapshot.ReadBytes(Path.Combine(b.SourceRoot,"large.txt")),Has.Length.EqualTo(3*1024*1024));}

}
