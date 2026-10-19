using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RemoteResolution
{
 private static ExternalSymbols Index(InventoryObject[] objects){var p=new TestProject();byte[] bytes=SphinxInventory.Write(new("remote","1",objects));File.WriteAllBytes(Path.Combine(p.Root,"objects.inv"),bytes);p.Configure(c=>c["inventories"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new InventoryInput("remote","objects.inv",RenderCache.Hash(bytes),"https://example.test/","remote","1","en")},ConfigurationJson.Options)));var b=p.Load();return ExternalSymbols.Load(b,InputSnapshot.Capture(b));}
 [Test]public void AmbiguousRemoteHasOneError(){var index=Index([new("x","std","label","a.html","A"),new("x","std","label","b.html","B")]);var d=new DiagnosticBag();Assert.That(index.Find("std","label","remote/x",new("index.md",1,1),d),Is.Null);Assert.That(d.Items.Select(x=>x.Code),Is.EqualTo(new[]{"DOC_REF_AMBIGUOUS"}));}
 [Test]public void MissingRemoteHasOneError(){var d=new DiagnosticBag();Index([]).Find("std","label","remote/missing",new("index.md",1,1),d);Assert.That(d.Items.Select(x=>x.Code),Is.EqualTo(new[]{"DOC_REF_MISSING"}));}

}
