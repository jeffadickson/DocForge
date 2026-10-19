using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class SimpleTables
{
 [Test]public void FinalCellIsNotTruncated(){var d=new DiagnosticBag();var source=SourceText.From("x.rst","/x.rst","====  ====\nName  Value\n====  ====\na     a much longer cell\n====  ====");Assert.That(RstTables.TryRender(source,0,d,out var rendered),Is.True);Assert.That(rendered.Source.Text,Does.Contain("a much longer cell"));Assert.That(d.Items,Is.Empty);}
 [Test]public void MissingClosingBorderIsExplicit(){var d=new DiagnosticBag();Assert.That(RstTables.TryRender(SourceText.From("x.rst","/x.rst","====  ====\nName  Value\n====  ====\na     b"),0,d,out _),Is.False);Assert.That(d.Items.Select(x=>x.Code),Does.Contain("DOC_RST_TABLE_UNSUPPORTED"));}

}
