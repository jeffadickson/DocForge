using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoApiXmlDiagnostics
{
 [Test]public void InvalidParameterDocumentationIsVisible(){var result=EvoApiFixture.Extract("public class C{ /// <summary>Run.</summary><param name=\"wrong\">Wrong.</param>\n public void Run(int value){} }");Assert.That(result.Diagnostics.Items.Any(d=>d.Code=="DOC_API_XML_DIAGNOSTIC" && d.Severity==Severity.Warning && d.Source?.Path=="api.cs"),Is.True);}

}
