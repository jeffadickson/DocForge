using NUnit.Framework;
using System.Xml.Linq;
namespace DocForge.NUnitTests;
public sealed class ReviewExceptionInheritance
{
 const string Parent="public class First:System.Exception{} public class Second:System.Exception{} public class Base { /// <summary>Run.</summary><exception cref=\"First\">Base first.</exception><exception cref=\"Second\">Base second.</exception>\npublic virtual void Run(){} }\n";
 [Test]public void AuthoredExceptionDoesNotHideOtherInheritedExceptions()
 {
  var result=EvoApiFixture.Extract(Parent+"public class Derived:Base { /// <inheritdoc/><exception cref=\"First\">Own first.</exception>\npublic override void Run(){} }",o=>o with{ExpandInheritdoc=true});
  var xml=XElement.Parse(result.Members.Single(m=>m.Id=="M:Derived.Run").Xml);var exceptions=xml.Elements("exception").ToArray();
  Assert.That(exceptions.Length,Is.EqualTo(2));Assert.That(exceptions.Single(e=>(string?)e.Attribute("cref")=="T:First").Value,Is.EqualTo("Own first."));Assert.That(exceptions.Single(e=>(string?)e.Attribute("cref")=="T:Second").Value,Is.EqualTo("Base second."));
 }
 [Test]public void InlineExceptionInheritanceSelectsMatchingCref()
 {
  var result=EvoApiFixture.Extract(Parent+"public class Derived:Base { /// <exception cref=\"Second\"><inheritdoc/></exception>\npublic override void Run(){} }",o=>o with{ExpandInheritdoc=true});
  var xml=XElement.Parse(result.Members.Single(m=>m.Id=="M:Derived.Run").Xml);Assert.That(xml.Element("exception")!.Value,Is.EqualTo("Base second."));
 }
 [TestCase("permission")][TestCase("seealso")]
 public void InheritedCrefSectionsRetainDistinctTargets(string tag){
  string source="public class First{} public class Second{} public class Base { /// <summary>Run.</summary><"+tag+" cref=\"First\">Base first.</"+tag+"><"+tag+" cref=\"Second\">Base second.</"+tag+">\npublic virtual void Run(){} }\npublic class Derived:Base { /// <inheritdoc/><"+tag+" cref=\"First\">Own first.</"+tag+">\npublic override void Run(){} }";
  var result=EvoApiFixture.Extract(source,o=>o with{ExpandInheritdoc=true});var xml=XElement.Parse(result.Members.Single(m=>m.Id=="M:Derived.Run").Xml);var sections=xml.Elements(tag).ToArray();Assert.That(sections.Length,Is.EqualTo(2));Assert.That(sections.Single(e=>(string?)e.Attribute("cref")=="T:First").Value,Is.EqualTo("Own first."));Assert.That(sections.Single(e=>(string?)e.Attribute("cref")=="T:Second").Value,Is.EqualTo("Base second."));
 }
}
