using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RemoteUnicode
{
 [Test]public void CanonicalUnicodeInventoryNamesResolve(){var p=new TestProject();byte[] bytes=SphinxInventory.Write(new("p","1",[new("café","dóm","kínd","x.html","Title")]));File.WriteAllBytes(Path.Combine(p.Root,"objects.inv"),bytes);p.Configure(c=>c["inventories"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new InventoryInput("r","objects.inv",RenderCache.Hash(bytes),"https://example.test/","p","1","en")},ConfigurationJson.Options)));var b=p.Load();var d=new DiagnosticBag();var result=ExternalSymbols.Load(b,InputSnapshot.Capture(b)).Find("do\u0301m","ki\u0301nd","r/cafe\u0301",new("x.md",1,1),d);Assert.That(result,Is.Not.Null);Assert.That(d.Items,Is.Empty);}

}
