using NUnit.Framework;
using System.Text.RegularExpressions;
namespace DocForge.NUnitTests;
public sealed class ReviewGlossary
{
 [Test]public void AliasesShareOneDefinitionAndSortAsOneGroup()
 {
  var d=new DiagnosticBag();var p=ReStructuredTextFrontend.Parse(SourceText.From("index.rst","index.rst",".. glossary::\n   :sorted:\n\n   CLI\n   command-line interface\n      A terminal interface.\n\n   API\n      An application interface."),d);
  string html=MarkdownFrontend.Render(p);Assert.That(d.Items,Is.Empty);
  Assert.That(Regex.Matches(html,"<dt ").Count,Is.EqualTo(3));Assert.That(Regex.Matches(html,"<dd>").Count,Is.EqualTo(2));
  Assert.That(html.IndexOf(">API</dt>",StringComparison.Ordinal),Is.LessThan(html.IndexOf(">CLI</dt>",StringComparison.Ordinal)));
  Assert.That(p.LocalSymbols.Where(s=>s.Kind=="term").Select(s=>s.Name),Is.EquivalentTo(new[]{"CLI","command-line interface","API"}));
 }
 [Test]public void DuplicateAliasesHaveRelatedSourceLocations()
 {
  var d=new DiagnosticBag();ReStructuredTextFrontend.Parse(SourceText.From("index.rst","index.rst",".. glossary::\n\n   CLI\n   CLI\n      Description."),d);
  Assert.That(d.Items.Any(x=>x.Code=="DOC_GLOSSARY_DUPLICATE"&&x.Related?.Count==1),Is.True);
 }
}
