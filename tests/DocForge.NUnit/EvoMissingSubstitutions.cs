using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoMissingSubstitutions
{
 [Test]public void UnknownSubstitutionHasAnActionableDiagnostic(){var d=new DiagnosticBag();ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst","|:heart:| and ``|literal|``"),d);var diagnostic=d.Items.Single();Assert.That(diagnostic.Code,Is.EqualTo("DOC_RST_SUBSTITUTION_MISSING"));Assert.That(diagnostic.Message,Does.Contain(":heart:"));}
}
