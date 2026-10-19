using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class RemoteTitles
{
 [Test]public void AutomaticTitleUsesInventoryDisplayName()
 {InventoryObject[] objects=[new("guide","std","doc","guide.html","Published guide")];var p=new TestProject();byte[] bytes=SphinxInventory.Write(new("remote","1",objects));File.WriteAllBytes(Path.Combine(p.Root,"objects.inv"),bytes);p.Configure(c=>c["inventories"]=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(new[]{new InventoryInput("remote","objects.inv",RenderCache.Hash(bytes),"https://example.test/","remote","1","en")},ConfigurationJson.Options)));var b=p.Load();var external=ExternalSymbols.Load(b,InputSnapshot.Capture(b));var d=new DiagnosticBag();var page=MarkdownFrontend.Parse("index.md",Path.Combine(b.SourceRoot,"index.md"),"# Home\n\n[old](xref:std:doc-title:@remote/guide)",d);SemanticResolver.Resolve(page,new SymbolIndex(b.Config,d),b.Config,d,external);Assert.That(MarkdownFrontend.Render(page),Does.Contain("Published guide"));Assert.That(page.Dependencies,Does.Contain(Path.Combine(p.Root,"objects.inv")));}

}
