using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class Utf8CoordinatePolicy
{
 [TestCase(0,1)][TestCase(1,2)][TestCase(2,2)][TestCase(4,2)][TestCase(5,3)][TestCase(6,4)]public void ByteOffsetsCountCompleteScalars(int bytes,int column){Assert.That(SourceCoordinates.AtUtf8("nested\\x.md","A🚀B",0,bytes).Column,Is.EqualTo(column));Assert.That(SourceCoordinates.AtUtf8("nested\\x.md","A🚀B",0,bytes).Path,Is.EqualTo("nested/x.md"));}

}
