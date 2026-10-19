using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class InventoryExportPolicy
{
 [TestCase("name\nwith-newline","std","label","x.html")]
 [TestCase("name","","label","x.html")]
 [TestCase("name","std","label","")]
 public void InvalidObjectsFail(string name,string domain,string kind,string url)
 {Expect.Error("DOC_INVENTORY_OBJECT",()=>SphinxInventory.Write(new("project","1",[new(name,domain,kind,url,"Title")])));}
 [Test] public void NewlineIdentityFails(){Expect.Error("DOC_INVENTORY_IDENTITY",()=>SphinxInventory.Write(new("p\nforged","1",[])));}

}
