using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class HeadingVolume
{
 [Test] public void CrLfUnicodeLabelsRetainCoordinates()
 {
  string text=string.Join("\r\n\r\n",Enumerable.Range(1,500).Select(i=>$"## Café 🚀 {i} {{#label-{i}}}"));
  var d=new DiagnosticBag();var p=MarkdownFrontend.Parse("guide.md","/guide.md",text,d);
  Assert.That(d.Items,Is.Empty);Assert.That(p.Headings,Has.Count.EqualTo(500));Assert.That(p.Headings[^1].Id,Is.EqualTo("label-500"));Assert.That(p.Headings[^1].Source.Line,Is.EqualTo(999));
 }
}
