using NUnit.Framework;
using System.Xml.Linq;
namespace DocForge.NUnitTests;
public sealed class ReviewGenericInheritance
{
 const string Base="/// <summary>Pair <typeparamref name=\"A\"/> and <typeparamref name=\"B\"/>.</summary><typeparam name=\"A\">First contract.</typeparam><typeparam name=\"B\">Second contract.</typeparam>\npublic class Base<A,B>{}\n";
 [Test]public void ReorderedArgumentsKeepTheirOwnDescriptions()
 {
  var result=EvoApiFixture.Extract(Base+"/// <inheritdoc/>\npublic class Derived<X,Y>:Base<Y,X>{}",o=>o with{ExpandInheritdoc=true});
  var xml=XElement.Parse(result.Members.Single(m=>m.Id.StartsWith("T:Derived",StringComparison.Ordinal)).Xml);
  Assert.That(xml.Elements("typeparam").Single(e=>(string?)e.Attribute("name")=="Y").Value,Is.EqualTo("First contract."));
  Assert.That(xml.Elements("typeparam").Single(e=>(string?)e.Attribute("name")=="X").Value,Is.EqualTo("Second contract."));
 }
 [TestCase(false)][TestCase(true)]public void PartiallyClosedAndMultilevelArgumentsStayValid(bool multilevel)
 {
  string code=Base+(multilevel?"/// <inheritdoc/>\npublic class Middle<V>:Base<int,V>{}\n":"")+"/// <inheritdoc/>\npublic class Derived<U>:"+(multilevel?"Middle<U>":"Base<int,U>")+"{}";
  var result=EvoApiFixture.Extract(code,o=>o with{ExpandInheritdoc=true});var xml=XElement.Parse(result.Members.Single(m=>m.Id.StartsWith("T:Derived",StringComparison.Ordinal)).Xml);
  Assert.That(xml.Elements("typeparam").Select(e=>(string?)e.Attribute("name")),Is.EqualTo(new[]{"U"}));
  Assert.That(xml.Element("typeparam")!.Value,Is.EqualTo("Second contract."));Assert.That(xml.Element("summary")!.Value,Does.Contain("int"));
  Assert.That(xml.Descendants("typeparamref").All(e=>(string?)e.Attribute("name")=="U"),Is.True);
 }
}
