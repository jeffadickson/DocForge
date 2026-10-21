using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class HardeningPackageCases
{
 [Test]public void PortableArchivePathsSupportUnicodeAndSpaces(){var p=new TestProject();Assert.That(ReleasePair.Confined(p.Root,"dir with spaces/λ.txt"),Is.EqualTo(Path.Combine(p.Root,"dir with spaces","λ.txt")));Assert.That(ReleasePair.Confined(p.Root,"directory/"),Does.StartWith(p.Root));}
 static (TestProject Project,PackageIdentity Package) Payload(bool duplicate,bool link){var p=new TestProject();string archive=Path.Combine(p.Root,"candidate.nupkg");using(var zip=System.IO.Compression.ZipFile.Open(archive,System.IO.Compression.ZipArchiveMode.Create)){foreach(var item in new[]{("DocForge.Cli.dll","cli"),("assets/a.bin","asset")}){using var writer=new StreamWriter(zip.CreateEntry("tools/net10.0/any/"+item.Item1).Open());writer.Write(item.Item2);p.Write(".store/docforge.cli/0.1.0-test/tool/tools/net10.0/any/"+item.Item1,item.Item2);}if(duplicate){using var writer=new StreamWriter(zip.CreateEntry("tools/net10.0/any/assets/A.bin").Open());writer.Write("asset");p.Write(".store/docforge.cli/0.1.0-test/tool/tools/net10.0/any/assets/A.bin","asset");}if(link){var entry=zip.CreateEntry("tools/net10.0/any/link.bin");entry.ExternalAttributes=unchecked((int)0xA0000000);using var writer=new StreamWriter(entry.Open());writer.Write("target");p.Write(".store/docforge.cli/0.1.0-test/tool/tools/net10.0/any/link.bin","target");}}return(p,new("0.1.0-test",new string('a',40),Data.HashFile(archive),archive));}
 [Test]public void DuplicatePayloadTargetFails(){var fixture=Payload(true,false);Assert.That(Assert.Throws<InvalidDataException>(()=>ReleasePair.VerifyPayload(fixture.Project.Root,fixture.Package))!.Message,Does.Contain("Duplicate"));}
 [Test]public void LinkPayloadFails(){var fixture=Payload(false,true);Assert.That(Assert.Throws<InvalidDataException>(()=>ReleasePair.VerifyPayload(fixture.Project.Root,fixture.Package))!.Message,Does.Contain("link"));}
 [Test]public void RegularPayloadPasses(){var fixture=Payload(false,false);Assert.DoesNotThrow(()=>ReleasePair.VerifyPayload(fixture.Project.Root,fixture.Package));}
 [TestCase("a/../b")][TestCase("a/./b")][TestCase("a//b")][TestCase("NUL.txt")][TestCase("aux/file")][TestCase("COM1.bin")][TestCase("file:stream")][TestCase("trailing.")][TestCase("trailing ")][TestCase("a?b")]
 public void AmbiguousArchivePathsFail(string relative){var p=new TestProject();Assert.Throws<InvalidDataException>(()=>ReleasePair.Confined(p.Root,relative));}
 [TestCase("COM¹")][TestCase("COM².txt")][TestCase("COM³.tar.gz")][TestCase("LPT¹")][TestCase("LPT².txt")][TestCase("LPT³.tar.gz")]
 public void SuperscriptDeviceNamesFail(string relative){var p=new TestProject();Assert.Throws<InvalidDataException>(()=>ReleasePair.Confined(p.Root,relative));}
 [Test]public void NonDeviceMultiDigitNamePasses(){var p=new TestProject();Assert.That(ReleasePair.Confined(p.Root,"COM10.txt"),Does.EndWith("COM10.txt"));}
}
