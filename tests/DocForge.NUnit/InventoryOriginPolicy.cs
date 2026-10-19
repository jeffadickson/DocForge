using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class InventoryOriginPolicy
{
 [TestCase("https://example.test/manual")][TestCase("https://example.test/manual/?q=1")][TestCase("https://example.test/manual/#x")]
 public void InventoryBaseMustBeADirectory(string url){var c=new BuildConfig{Inventories=[new("r","r.inv",new string('a',64),url,"p","1","en")]};Expect.Error("DOC_INVENTORY_CONFIG",()=>ConfigurationValidator.Validate(new(c,"x.json",new HashSet<string>())));}

}
