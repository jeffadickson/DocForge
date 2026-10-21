using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class HardeningCaptureCases
{
 static string Snapshot(TestProject p){string directory=Path.Combine(p.Root,"capture");Data.Write(Path.Combine(directory,"inputs.json"),new{sourceParent="fixture",files=Verification.Inputs(p.Root)});return directory;}
 [Test]public void AddedSourceIsReported(){var p=new TestProject();string d=Snapshot(p);p.Write("src/new.cs","new");var error=Assert.Throws<InvalidDataException>(()=>Verification.Check(p.Root,d));Assert.That(error!.Message,Does.Contain("src/new.cs"));}
 [Test]public void RemovedSourceIsReported(){var p=new TestProject();p.Write("src/deleted.cs","old");string d=Snapshot(p);File.Delete(Path.Combine(p.Root,"src/deleted.cs"));Assert.That(Assert.Throws<InvalidDataException>(()=>Verification.Check(p.Root,d))!.Message,Does.Contain("src/deleted.cs"));}
 [TestCase(".gitattributes")][TestCase("Directory.Build.targets")][TestCase("Directory.Packages.props")][TestCase("NuGet.Config")][TestCase("iterations/runs/active/journal.jsonl")]
 public void PolicyInputsInvalidateCapture(string path){var p=new TestProject();p.Write(path,"before");string d=Snapshot(p);p.Write(path,"after");Assert.That(Assert.Throws<InvalidDataException>(()=>Verification.Check(p.Root,d))!.Message,Does.Contain(path));}
 [TestCase("../escape")][TestCase("/absolute")][TestCase("a//b")][TestCase("a/./b")]
 public void UnsafeCaptureKeysFail(string path){var p=new TestProject();string d=Path.Combine(p.Root,"capture");Data.Write(Path.Combine(d,"inputs.json"),new{files=new Dictionary<string,string>{{path,new string('a',64)}}});Assert.Throws<InvalidDataException>(()=>Verification.ReadCapture(d));}
 [Test]public void ChangesAreSorted(){var p=new TestProject();string d=Snapshot(p);p.Write("src/z","z");p.Write("src/a","a");Assert.That(Assert.Throws<InvalidDataException>(()=>Verification.Check(p.Root,d))!.Message,Does.EndWith("src/a, src/z"));}
[TestCase("iterations/checkpoints/010.json")][TestCase("iterations/runs/active/checkpoints/010.json")][TestCase("iterations/runs/active/001.json")][TestCase("iterations/runs/active/checkpoints/010/Summary.json")]
public void EvidenceInputsInvalidateCapture(string path){var p=new TestProject();p.Write(path,"{}");string d=Snapshot(p);p.Write(path,"{\"changed\":true}");Assert.Throws<InvalidDataException>(()=>Verification.Check(p.Root,d));}
[TestCase("invalid")][TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n")]
public void InvalidHashFails(string hash){var p=new TestProject();string d=Path.Combine(p.Root,"capture");Data.Write(Path.Combine(d,"inputs.json"),new{files=new Dictionary<string,string>{{"src/a",hash}}});Assert.Throws<InvalidDataException>(()=>Verification.ReadCapture(d));}
}
