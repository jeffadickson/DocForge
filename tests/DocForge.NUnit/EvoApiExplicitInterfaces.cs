using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiExplicitInterfaces
{
 [Test]public void ExplicitContractIsIncludedButPrivateHelpersAreNot(){var result=EvoApiFixture.Extract("public interface I{void Run();} public class C:I{void I.Run(){} private void Hidden(){}}");Assert.That(result.Members.Any(m=>m.Id.Contains("#Run",StringComparison.Ordinal)),Is.True);Assert.That(result.Members.Any(m=>m.Name.Contains("Hidden",StringComparison.Ordinal)),Is.False);}

}
