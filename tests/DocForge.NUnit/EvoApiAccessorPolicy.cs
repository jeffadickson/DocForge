using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoApiAccessorPolicy
{
 [Test]public void PropertyAccessorsDoNotBecomeIndependentMembers(){var(members,_)=EvoApiFixture.Extract("public class A{public int Value{get;set;}}");Assert.That(members.Any(x=>x.Id=="P:A.Value"),Is.True);Assert.That(members.Any(x=>x.Id.Contains("get_Value",StringComparison.Ordinal)||x.Id.Contains("set_Value",StringComparison.Ordinal)),Is.False);}
}
