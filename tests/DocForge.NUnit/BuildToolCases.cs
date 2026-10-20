using System.IO.Compression;
using System.Text.Json.Nodes;
using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class BuildToolCases
{
 static TestProject Fixture(){var p=new TestProject();p.Write("requirements/requirements.json","{\"requirements\":[{\"id\":\"DOC-001\",\"status\":\"Proposed\",\"acceptance\":\"Full gate pending\"}]}");return p;}
 static void Write(TestProject p,string path,object value)=>p.Write(path,System.Text.Json.JsonSerializer.Serialize(value));
 [Test]public void EvidenceRunsAndExplicitCasesRemainScoped(){
  var p=Fixture();Write(p,"iterations/journal.jsonl",new{pass=1,requirements=new[]{"DOC-001"}});Write(p,"iterations/runs/later/journal.jsonl",new{iteration=1,requirements=new[]{"DOC-001"}});
  Write(p,"iterations/checkpoints/050.json",new{checkpoint=50,outcome="passed",sourceCommit=new string('a',40),platform="fixture",cases=new[]{new{name="explicit",outcome="passed",requirements=new[]{"DOC-001"}}}});
  Write(p,"iterations/runs/later/checkpoints/050.json",new{checkpoint=50,outcome="passed",sourceParent=new string('b',40),platform="fixture",tests=new{Passed=200},cases=new[]{new{name="unmapped",outcome="Passed"}}});Write(p,"iterations/runs/review/001.json",new{iteration=1,reviewer="AI",decision="accept",score=7});
  var result=EvidenceIndex.Generate(p.Root);var r=result["requirements"]!["DOC-001"]!;Assert.That(r["assignments"]!.AsArray().Count,Is.EqualTo(2));Assert.That(r["cases"]!.AsArray().Count,Is.EqualTo(1));Assert.That(Data.Text(r["status"]),Is.EqualTo("Proposed"));Assert.That(Data.Text(r["verification"]),Is.EqualTo("full-acceptance-pending"));Assert.That(Data.Text(r["acceptance"]),Is.EqualTo("Full gate pending"));Assert.That(result["unmappedCases"]!.AsArray().Count,Is.EqualTo(1));Assert.That(result["productReviews"]!.AsArray().Count,Is.EqualTo(1));Assert.That(JsonNode.DeepEquals(result,EvidenceIndex.Generate(p.Root)),Is.True);
 }
 [Test]public void UnknownRequirementFailsClosed(){var p=Fixture();Write(p,"iterations/journal.jsonl",new{pass=1,requirements=new[]{"DOC-999"}});Assert.Throws<InvalidDataException>(()=>EvidenceIndex.Generate(p.Root));}
 [TestCase(null)][TestCase("wrong")][TestCase("aaaaaa")][TestCase("gggggggggggggggggggggggggggggggggggggggg")]
 public void MissingOrInvalidProvenanceFails(string? source){var p=Fixture();Write(p,"iterations/checkpoints/050.json",new{checkpoint=50,outcome="passed",sourceCommit=source,platform="fixture"});Assert.Throws<InvalidDataException>(()=>EvidenceIndex.Generate(p.Root));}
 [Test]public void FilenameCannotClaimAnotherCheckpoint(){var p=Fixture();Write(p,"iterations/checkpoints/050.json",new{checkpoint=100,outcome="passed",sourceCommit=new string('a',40),platform="fixture"});Assert.Throws<InvalidDataException>(()=>EvidenceIndex.Generate(p.Root));}
 [Test]public void AbbreviatedSourceIsFlagged(){var p=Fixture();Write(p,"iterations/checkpoints/050.json",new{checkpoint=50,outcome="passed",sourceCommit="abcdef1",platform="fixture"});var result=EvidenceIndex.Generate(p.Root);Assert.That(Data.Text(result["runReports"]![0]!["sourceIdentityKind"]),Is.EqualTo("abbreviated-sha-unresolved"));Assert.That(result["provenanceWarnings"]!.AsArray().Count,Is.EqualTo(1));}
 [Test]public void BuildOnlyPlatformRemainsUnknown(){var p=Fixture();Write(p,"iterations/checkpoints/025.json",new{checkpoint=25,outcome="passed",sourceParent=new string('a',40),buildSucceeded=true,tests=(object?)null});var result=EvidenceIndex.Generate(p.Root);Assert.That(result["runReports"]![0]!["platform"],Is.Null);Assert.That(result["provenanceWarnings"]!.AsArray().Count,Is.EqualTo(1));}
 [Test]public void PortMatchesExistingRealIndex(){
  var actual=EvidenceIndex.Generate(Suite.Root);var saved=Data.Read(Path.Combine(Suite.Root,"iterations/evidence-index.json"));
  foreach(string section in new[]{"runReports","productReviews"})foreach(var row in actual[section]!.AsArray()){
   string path=Data.Text(row!["path"]);
   Assert.That(Data.Text(row["sha256"]),Is.EqualTo(Data.HashFile(Path.Combine(Suite.Root,path))),path);
   // Saved digests describe an earlier capture, not this checkout. The frozen audit guards history.
   var prior=saved[section]!.AsArray().Single(r=>Data.Text(r!["path"])==path)!;
   prior["sha256"]=row["sha256"]!.DeepClone();
  }
  Assert.That(JsonNode.DeepEquals(actual,saved),Is.True);
 }
 [Test]public void FrozenAuditDetectsCorruptionAndUsesPinnedRevision(){
  var p=new TestProject();Commands.Git(p.Root,"init");Commands.Git(p.Root,"config","user.name","Fixture");Commands.Git(p.Root,"config","user.email","fixture@example.test");p.Write("report.json","{\"outcome\":\"passed\"}\n");Commands.Git(p.Root,"add","report.json");Commands.Git(p.Root,"commit","-m","Frozen");string frozen=Commands.Git(p.Root,"rev-parse","HEAD");HistoricalAudit.VerifyFrozenFile(p.Root,frozen,"report.json");p.Write("report.json","corrupted");Assert.Throws<InvalidDataException>(()=>HistoricalAudit.VerifyFrozenFile(p.Root,frozen,"report.json"));Commands.Git(p.Root,"add","report.json");Commands.Git(p.Root,"commit","-m","Later");p.Write("report.json","{\"outcome\":\"passed\"}\n");HistoricalAudit.VerifyFrozenFile(p.Root,frozen,"report.json");Assert.Throws<InvalidDataException>(()=>HistoricalAudit.VerifyFrozenFile(p.Root,"HEAD","report.json"));
 }
 static string Package(TestProject p,string? relative=null){string path=Path.Combine(p.Root,"candidate.nupkg");using var zip=ZipFile.Open(path,ZipArchiveMode.Create);using(var writer=new StreamWriter(zip.CreateEntry("DocForge.Cli.nuspec").Open()))writer.Write("<package><metadata><id>DocForge.Cli</id><version>0.1.0-a</version><repository commit=\""+new string('a',40)+"\"/></metadata></package>");if(relative is not null){using(var writer=new StreamWriter(zip.CreateEntry("tools/net10.0/any/DocForge.Cli.dll").Open()))writer.Write("cli");using(var writer=new StreamWriter(zip.CreateEntry("tools/net10.0/any/"+relative).Open()))writer.Write("long-payload");}return path;}
 [Test]public void PackageHashVersionAndSourceAreVerified(){var p=new TestProject();string path=Package(p),hash=Data.HashFile(path),source=new string('a',40);ReleasePair.Inspect(path,hash,"0.1.0-a",source);Assert.Throws<InvalidDataException>(()=>ReleasePair.Inspect(path,new string('0',64),"0.1.0-a",source));Assert.Throws<InvalidDataException>(()=>ReleasePair.Inspect(path,hash,"wrong",source));Assert.Throws<InvalidDataException>(()=>ReleasePair.Inspect(path,hash,"0.1.0-a",new string('b',40)));}
 [TestCase(0)][TestCase(1)][TestCase(2)]public void SameVersionHashOrSourceCannotCountAsPair(int field){var a=new PackageIdentity("a","a","a","unused");var b=new PackageIdentity(field==0?"a":"b",field==1?"a":"b",field==2?"a":"b","unused");Assert.Throws<InvalidDataException>(()=>ReleasePair.ValidatePair(a,b));}
 [Test]public void AuthoredSnapshotDetectsAddedFilesAndIgnoresGeneratedState(){var p=new TestProject();var before=ReleasePair.Authored(p.Root);p.Write("_site/index.html","generated");Assert.That(before.SequenceEqual(ReleasePair.Authored(p.Root)),Is.True);p.Write("new.md","new");Assert.That(before.SequenceEqual(ReleasePair.Authored(p.Root)),Is.False);}
 [Test]public void InstalledPayloadAndLongPathsAreVerified(){var p=new TestProject();string relative="assets/"+new string('x',180)+".bin",path=Package(p,relative);string installed=".store/docforge.cli/0.1.0-a/tool/tools/net10.0/any/";p.Write(installed+"DocForge.Cli.dll","cli");p.Write(installed+relative,"long-payload");var identity=new PackageIdentity("0.1.0-a",new string('a',40),Data.HashFile(path),path);ReleasePair.VerifyPayload(p.Root,identity);p.Write(installed+relative,"wrong-cache-bytes");Assert.Throws<InvalidDataException>(()=>ReleasePair.VerifyPayload(p.Root,identity));}
 [TestCase("../escape")][TestCase("/absolute")][TestCase("folder\\escape")]
 public void ArchivedPathsCannotEscape(string relative){var p=new TestProject();Assert.Throws<InvalidDataException>(()=>ReleasePair.Confined(p.Root,relative));}
 [Test]public void RequirementParentMutationIsRejected(){var p=new TestProject();foreach(string relative in new[]{"requirements/docforge.sdoc","requirements/archive/baseline-r5.json","docs/developer-manual.md"})p.Write(relative,File.ReadAllText(Path.Combine(Suite.Root,relative)));p.Write("requirements/docforge.sdoc",File.ReadAllText(Path.Combine(p.Root,"requirements/docforge.sdoc")).Replace("VALUE: DOC-001","VALUE: DOC-999"));Assert.Throws<InvalidDataException>(()=>Requirements.Execute(p.Root,true));}
}
