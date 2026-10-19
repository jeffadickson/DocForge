using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiInterfaceDocs
{
 [Test]public void OneInterfaceSuppliesItsContract(){var result=EvoApiFixture.Extract("public interface I { /// <summary>Contract.</summary>\n void Run(); } public class C:I { /// <inheritdoc/>\n public void Run(){} }",o=>o with{ExpandInheritdoc=true});Assert.That(result.Members.Single(m=>m.Id=="M:C.Run").Xml,Does.Contain("Contract."));}
 [Test]public void MultipleContractsNeedCref(){var result=EvoApiFixture.Extract("public interface I {void Run();} public interface J{void Run();} public class C:I,J { /// <inheritdoc/>\n public void Run(){} }",o=>o with{ExpandInheritdoc=true});Assert.That(result.Diagnostics.Items.Select(d=>d.Code),Does.Contain("DOC_API_INHERITDOC_AMBIGUOUS"));}

}
