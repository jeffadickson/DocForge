using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class InventoryBudget
{
 [TestCase(0)][TestCase(-1)][TestCase(67108865)]
 public void InvalidBudgetFails(int budget){Expect.Error("DOC_INVENTORY_LIMIT",()=>SphinxInventory.Read([],budget));}
 [Test] public void CompressedBombIsBounded(){byte[] bytes=SphinxInventory.Write(new("p","1",[new("n","std","label","a.html",new string('x',100000))]));Expect.Error("DOC_INVENTORY_FORMAT",()=>SphinxInventory.Read(bytes,1024));}

}
