using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class PreviewSeparators
{
 [TestCase("/manual//etc/passwd")][TestCase("/manual/%2fsecret")][TestCase("/manual/a//b.html")]
 public void RootedSuffixesFail(string request){Assert.That(StaticPaths.RequestFile(request,"/manual/"),Is.Null);}
 [Test]public void NormalNestedDirectoryRemainsReachable(){Assert.That(StaticPaths.RequestFile("/manual/nested/","/manual/"),Is.EqualTo("nested/index.html"));}

}
