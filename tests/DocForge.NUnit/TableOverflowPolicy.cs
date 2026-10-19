using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class TableOverflowPolicy
{
 [Test]public void ContentBetweenColumnsNeverDisappearsSilently(){var d=new DiagnosticBag();var source=SourceText.From("x.rst","/x.rst","====  ====\nName  Value\n====  ====\nlonger value\n====  ====");Assert.That(RstTables.TryRender(source,0,d,out _),Is.False);Assert.That(d.Items.Select(x=>x.Code),Does.Contain("DOC_RST_TABLE_UNSUPPORTED"));}

}
