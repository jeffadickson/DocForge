using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class HardeningArtifactCases
{
 static string Fixture(){var p=new TestProject();p.Write("evidence/inputs.json","{}");p.Write("evidence/a.txt","original");string d=Path.Combine(p.Root,"evidence");Data.Write(Path.Combine(d,"verification.json"),new{sourceDigest=Data.HashFile(Path.Combine(d,"inputs.json")),artifacts=new Dictionary<string,string>{{"a.txt",Data.HashFile(Path.Combine(d,"a.txt"))}}});return d;}
 [Test]public void ValidManifestPassesWithoutMutation(){string d=Fixture();string before=Data.HashFile(Path.Combine(d,"verification.json"));Verification.VerifyArtifacts(d);Assert.That(Data.HashFile(Path.Combine(d,"verification.json")),Is.EqualTo(before));}
 [Test]public void MissingArtifactFails(){string d=Fixture();File.Delete(Path.Combine(d,"a.txt"));Assert.That(Assert.Throws<InvalidDataException>(()=>Verification.VerifyArtifacts(d))!.Message,Does.Contain("a.txt: missing"));}
 [Test]public void ChangedArtifactFails(){string d=Fixture();File.WriteAllText(Path.Combine(d,"a.txt"),"changed");Assert.That(Assert.Throws<InvalidDataException>(()=>Verification.VerifyArtifacts(d))!.Message,Does.Contain("a.txt: changed"));}
 [TestCase("../escape")][TestCase("a/../b")][TestCase("/absolute")][TestCase("C:/absolute")][TestCase("a\\b")][TestCase("a//b")]
 public void UnsafeManifestPathFails(string key){string d=Fixture();var report=Data.Read(Path.Combine(d,"verification.json"));report["artifacts"]=new System.Text.Json.Nodes.JsonObject{[key]=new string('a',64)};Data.Write(Path.Combine(d,"verification.json"),report);Assert.Throws<InvalidDataException>(()=>Verification.VerifyArtifacts(d));}
 [TestCase("bad")][TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n")]
 public void InvalidDigestFails(string hash){string d=Fixture();var report=Data.Read(Path.Combine(d,"verification.json"));report["artifacts"]!["a.txt"]=hash;Data.Write(Path.Combine(d,"verification.json"),report);Assert.Throws<InvalidDataException>(()=>Verification.VerifyArtifacts(d));}
 [Test]public void ChangedCaptureFails(){string d=Fixture();File.WriteAllText(Path.Combine(d,"inputs.json"),"changed");Assert.That(Assert.Throws<InvalidDataException>(()=>Verification.VerifyArtifacts(d))!.Message,Does.Contain("Source capture"));}
}
