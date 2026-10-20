using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoConfval
{
 [Test]public void ConfigurationValueHasDomainTarget(){var d=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("part.rst","part.rst",".. confval:: output_path\n\n   Destination.\n"),d);var symbol=page.LocalSymbols.Single(x=>x.Kind=="confval");Assert.That(symbol.Domain,Is.EqualTo("std"));Assert.That(symbol.Name,Is.EqualTo("output_path"));Assert.That(MarkdownFrontend.Render(page),Does.Contain("Destination."));Assert.That(d.Items,Is.Empty);}
 [Test]public void ConfigurationRoleUsesStandardNamespace(){var d=new DiagnosticBag();string result=RstInline.Convert(":confval:`output_path`",new("part.rst",1,1),d);Assert.That(result,Does.Contain("xref:std:confval:output_path"));Assert.That(d.Items,Is.Empty);}
}
