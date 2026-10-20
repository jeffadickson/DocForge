using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoApiExtensionSignatures
{
 [Test]public void ExtensionReceiverRetainsThisModifier(){var(members,_)=EvoApiFixture.Extract("public static class Extensions{public static int CountLetters(this string value)=>value.Length;}");Assert.That(members.Single(x=>x.Id=="M:Extensions.CountLetters(System.String)").Signature,Does.Contain("this string value"));}
}
