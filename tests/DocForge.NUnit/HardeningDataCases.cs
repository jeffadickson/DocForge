using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class HardeningDataCases
{
 [Test]public void SerializationFailurePreservesPreviousFile(){var p=new TestProject();string file=Path.Combine(p.Root,"report.json");File.WriteAllText(file,"previous");var cycle=new System.Collections.Generic.List<object>();cycle.Add(cycle);Assert.Throws<System.Text.Json.JsonException>(()=>Data.Write(file,cycle));Assert.That(File.ReadAllText(file),Is.EqualTo("previous"));}
 [Test]public void InvalidValueCreatesNoDirectory(){var p=new TestProject();string root=Path.Combine(p.Root,"uncreated");var cycle=new System.Collections.Generic.List<object>();cycle.Add(cycle);Assert.Throws<System.Text.Json.JsonException>(()=>Data.Write(Path.Combine(root,"x.json"),cycle));Assert.That(Directory.Exists(root),Is.False);}
 [Test]public void FailedMoveLeavesNoTemporaryFile(){var p=new TestProject();string target=Path.Combine(p.Root,"target");Directory.CreateDirectory(target);var error=Assert.Catch(()=>Data.Write(target,new{x=1}));Assert.That(error,Is.InstanceOf<IOException>().Or.InstanceOf<UnauthorizedAccessException>());Assert.That(Directory.GetFiles(p.Root,"target.*.tmp"),Is.Empty);Assert.That(Directory.Exists(target),Is.True);}
 [TestCase(0)][TestCase(1048577)]public void StreamingHashMatchesBytes(int size){var p=new TestProject();byte[] data=new byte[size];new Random(17).NextBytes(data);string file=Path.Combine(p.Root,"binary");File.WriteAllBytes(file,data);Assert.That(Data.HashFile(file),Is.EqualTo(Data.Hash(data)));}
 [Test]public void NumberedFilesAreAsciiAndOrdered(){var p=new TestProject();foreach(string name in new[]{"100.json","010.json","٠١٠.json","1.json","001.json.bak"})p.Write("reports/"+name,"{}");Assert.That(Data.Numbered(Path.Combine(p.Root,"reports")).Select(Path.GetFileName),Is.EqualTo(new[]{"010.json","100.json"}));}
 [Test]public void JsonReplacementIsUtf8WithoutBom(){var p=new TestProject();string file=Path.Combine(p.Root,"report.json");Data.Write(file,new{value="old"});Data.Write(file,new{value="café λ"});byte[] bytes=File.ReadAllBytes(file);Assert.That(bytes[0],Is.EqualTo((byte)'{'));Assert.That(System.Text.Encoding.UTF8.GetString(bytes),Does.EndWith("\n"));Assert.That(Data.Text(Data.Read(file)["value"]),Is.EqualTo("café λ"));Assert.That(Directory.GetFiles(p.Root,"*.tmp"),Is.Empty);}
}
