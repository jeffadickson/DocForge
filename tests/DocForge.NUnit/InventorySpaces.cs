using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class InventorySpaces
{
 [Test]public void NamesWithSpacesRoundTrip(){var item=new InventoryObject("some label with spaces","std","label","guide.html#target","Display name");Assert.That(SphinxInventory.Read(SphinxInventory.Write(new("p","1",[item]))).Objects,Is.EqualTo(new[]{item}));}
 [Test]public void UriDollarExpandsCanonicalName(){var item=new InventoryObject("name","py","class","api.html#$","Name");Assert.That(SphinxInventory.Read(SphinxInventory.Write(new("p","1",[item]))).Objects[0].Uri,Is.EqualTo("api.html#name"));}

}
