using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class ReviewHeadingLevels
{
 [Test]public void VisibleNestedSectionsShareHierarchyButDisabledSectionsDoNot()
 {
  var d=new DiagnosticBag();var p=ReStructuredTextFrontend.Parse(SourceText.From("index.rst","index.rst","Title\n=====\n\n.. only:: missing\n\n   Hidden\n   ~~~~~~\n\n.. only:: html\n\n   Visible\n   -------\n\n.. compound::\n\n   Outside\n   -------\n\nLower\n^^^^^"),d);
  Assert.That(d.Items,Is.Empty);Assert.That(p.Headings.Select(h=>h.Title),Is.EqualTo(new[]{"Title","Visible","Outside","Lower"}));Assert.That(p.Headings.Select(h=>h.Level),Is.EqualTo(new[]{1,2,2,3}));
 }
 [Test]public void OverlineAndUnderlineStylesRemainDifferentAcrossNesting()
 {
  var d=new DiagnosticBag();var p=ReStructuredTextFrontend.Parse(SourceText.From("index.rst","index.rst","========\nDocument\n========\n\nSection\n=======\n\n.. only:: html\n\n   Subsection\n   ----------"),d);
  Assert.That(d.Items,Is.Empty);Assert.That(p.Headings.Select(h=>h.Level),Is.EqualTo(new[]{1,2,3}));
 }
}
