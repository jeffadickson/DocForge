using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class InventoryHeaderPolicy
{
 [Test] public void InvalidHeaderUtf8Fails(){Expect.Error("DOC_INVENTORY_FORMAT",()=>SphinxInventory.Read([255,10]));}
 [Test] public void UnsupportedVersionFails(){Expect.Error("DOC_INVENTORY_FORMAT",()=>SphinxInventory.Read(System.Text.Encoding.UTF8.GetBytes("# Sphinx inventory version 1\n")));}
 [Test] public void EmptyInventoryRoundTrips(){var value=SphinxInventory.Read(SphinxInventory.Write(new("Café","v2",[])));Assert.That(value.Project,Is.EqualTo("Café"));Assert.That(value.Objects,Is.Empty);}

}
