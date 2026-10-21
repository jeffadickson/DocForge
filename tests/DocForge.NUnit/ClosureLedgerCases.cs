using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
using System.Text.Json.Nodes;
namespace DocForge.NUnitTests;
public sealed class ClosureLedgerCases
{
 sealed class Fixture {
  public string Root {get;}=new TestProject().Root;
  public JsonArray Rows {get;}=new(new JsonObject{["id"]="DOC-031",["requirement"]="DocForge shall exercise the fixture.",["acceptance"]="Acceptance fixture."});
  public JsonObject Ledger {get;}
  public JsonObject Claim=>Ledger["requirements"]!["DOC-031"]!.AsObject();
  public string Dir(string platform)=>Path.Combine(Root,"evidence",platform);
  public JsonObject Run(string platform)=>Ledger["runs"]!.AsArray().Single(r=>Data.Text(r!["platform"])==platform)!.AsObject();
  public Fixture(){Directory.CreateDirectory(Path.Combine(Root,"src"));File.WriteAllText(Path.Combine(Root,"src/probe.cs"),"// fixed compiler input\n");Commands.Git(Root,"init");Commands.Git(Root,"add","src");Commands.Git(Root,"-c","user.name=DocForge fixture","-c","user.email=fixture@example.invalid","commit","-m","fixture");string commit=Commands.Git(Root,"rev-parse","HEAD");
   Ledger=new JsonObject{["schemaVersion"]=1,["sourceCommit"]=commit,["requirements"]=new JsonObject{["DOC-031"]=new JsonObject{["requirement"]="DocForge shall exercise the fixture.",["requirementSha256"]=ClosureEvidence.AcceptanceHash("DocForge shall exercise the fixture."),["acceptance"]="Acceptance fixture.",["acceptanceSha256"]=ClosureEvidence.AcceptanceHash("Acceptance fixture."),["tests"]=new JsonArray("Closure031_A")}},["runs"]=new JsonArray()};
   foreach(string platform in new[]{"windows","linux"}){string d=Dir(platform);Directory.CreateDirectory(d);Data.Write(Path.Combine(d,"inputs.json"),new{sourceParent=commit,files=new Dictionary<string,string>{{"src/probe.cs",Data.HashFile(Path.Combine(Root,"src/probe.cs"))}}});Trx(platform,"<UnitTestResult testName=\"Closure031_A\" outcome=\"Passed\"/>");Data.Write(Path.Combine(d,"verification.json"),new{sourceParent=commit,outcome="passed",platform=platform=="windows"?"Microsoft Windows":"Ubuntu Linux",tests=new{Passed=1,Failed=0,NotExecuted=0}});Ledger["runs"]!.AsArray().Add(new JsonObject{["platform"]=platform,["directory"]="evidence/"+platform});Refresh(platform);}Save();
  }
  public void Trx(string platform,string results,string summary="Completed")=>File.WriteAllText(Path.Combine(Dir(platform),"results.trx"),"<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\"><Results>"+results+"</Results><ResultSummary outcome=\""+summary+"\"/></TestRun>");
  public JsonObject Report(string platform)=>Data.Read(Path.Combine(Dir(platform),"verification.json")).AsObject();
  public void Report(string platform,Action<JsonObject> edit){var report=Report(platform);edit(report);Data.Write(Path.Combine(Dir(platform),"verification.json"),report);Refresh(platform);}
  public void Capture(string platform,Action<JsonObject> edit){var capture=Data.Read(Path.Combine(Dir(platform),"inputs.json")).AsObject();edit(capture);Data.Write(Path.Combine(Dir(platform),"inputs.json"),capture);Refresh(platform);}
  public void Refresh(string platform){string d=Dir(platform);var report=Report(platform);report["sourceDigest"]=Data.HashFile(Path.Combine(d,"inputs.json"));report["artifacts"]=new JsonObject{["inputs.json"]=Data.HashFile(Path.Combine(d,"inputs.json")),["results.trx"]=Data.HashFile(Path.Combine(d,"results.trx"))};Data.Write(Path.Combine(d,"verification.json"),report);Run(platform)["reportSha256"]=Data.HashFile(Path.Combine(d,"verification.json"));}
  public void Save()=>Data.Write(Path.Combine(Root,ClosureEvidence.Ledger),Ledger);
  public IReadOnlySet<string> Validate()=>ClosureEvidence.Validate(Root,Rows);
 }
 static void Reject(Action<Fixture> change,string message){var f=new Fixture();change(f);f.Save();Assert.That(Assert.Catch(()=>f.Validate())!.Message,Does.Contain(message));}
 [Test]public void CompleteEvidencePassesWithoutMutation(){var f=new Fixture();string before=Data.HashFile(Path.Combine(f.Root,ClosureEvidence.Ledger));Assert.That(f.Validate(),Does.Contain("DOC-031"));Assert.That(Data.HashFile(Path.Combine(f.Root,ClosureEvidence.Ledger)),Is.EqualTo(before));}
 [Test]public void MissingLedgerFails(){var f=new Fixture();File.Delete(Path.Combine(f.Root,ClosureEvidence.Ledger));Assert.Throws<FileNotFoundException>(()=>f.Validate());}
 [Test]public void UnsupportedSchemaFails()=>Reject(f=>f.Ledger["schemaVersion"]=2,"schema");
 [Test]public void MissingClaimsFail()=>Reject(f=>f.Ledger.Remove("requirements"),"claims");
 [Test]public void EmptyClaimsFail()=>Reject(f=>f.Ledger["requirements"]=new JsonObject(),"no claims");
 [Test]public void UnknownRequirementFails()=>Reject(f=>f.Ledger["requirements"]!["DOC-999"]=f.Claim.DeepClone(),"Unknown");
 [Test]public void ChangedAcceptanceFails()=>Reject(f=>f.Rows[0]!["acceptance"]="New acceptance.","Stale acceptance");
 [Test]public void WrongAcceptanceDigestFails()=>Reject(f=>f.Claim["acceptanceSha256"]=new string('a',64),"Stale acceptance");
 [Test]public void MissingTestsFail()=>Reject(f=>f.Claim.Remove("tests"),"tests are required");
 [Test]public void EmptyTestsFail()=>Reject(f=>f.Claim["tests"]=new JsonArray(),"tests are required");
[Test]public void DuplicateTestsFail()=>Reject(f=>f.Claim["tests"]=new JsonArray("Closure031_A","Closure031_A"),"duplicate closure test");
[Test]public void InvalidTestNameFails()=>Reject(f=>f.Claim["tests"]=new JsonArray("AnyOldPassingTest"),"closure test");
[Test]public void MissingWindowsFails()=>Reject(f=>f.Ledger["runs"]!.AsArray().RemoveAt(0),"Windows and Linux");
[Test]public void MissingLinuxFails()=>Reject(f=>f.Ledger["runs"]!.AsArray().RemoveAt(1),"Windows and Linux");
[Test]public void DuplicatePlatformFails()=>Reject(f=>f.Ledger["runs"]!.AsArray().Add(f.Run("windows").DeepClone()),"Duplicate");
[Test]public void UnknownPlatformFails()=>Reject(f=>f.Run("windows")["platform"]="other","unknown");
[Test]public void ForgedPlatformFails()=>Reject(f=>f.Report("windows",r=>r["platform"]="Ubuntu Linux"),"platform evidence");
[Test]public void ChangedReportFails()=>Reject(f=>File.AppendAllText(Path.Combine(f.Dir("windows"),"verification.json")," "),"hash mismatch");
[Test]public void ChangedCaptureBytesFail()=>Reject(f=>File.AppendAllText(Path.Combine(f.Dir("windows"),"inputs.json")," "),"hash mismatch");
[Test]public void ChangedTrxBytesFail()=>Reject(f=>File.AppendAllText(Path.Combine(f.Dir("windows"),"results.trx")," "),"hash mismatch");
[Test]public void FailedRunFails()=>Reject(f=>f.Report("windows",r=>r["outcome"]="failed"),"did not pass");
[Test]public void WrongReportParentFails()=>Reject(f=>f.Report("windows",r=>r["sourceParent"]=new string('a',40)),"commit mismatch");
[Test]public void WrongCaptureParentFails()=>Reject(f=>f.Capture("windows",r=>r["sourceParent"]=new string('a',40)),"commit mismatch");
[Test]public void MissingRequiredCaseFails()=>Reject(f=>{f.Trx("windows","<UnitTestResult testName=\"Other\" outcome=\"Passed\"/>");f.Refresh("windows");},"did not pass exactly once");
[Test]public void SkippedRequiredCaseFails()=>Reject(f=>{f.Trx("windows","<UnitTestResult testName=\"Closure031_A\" outcome=\"NotExecuted\"/>");f.Report("windows",r=>r["tests"]=new JsonObject{["Passed"]=0,["Failed"]=0,["NotExecuted"]=1});},"did not pass exactly once");
[Test]public void DuplicateRequiredCaseFails()=>Reject(f=>{f.Trx("windows","<UnitTestResult testName=\"Closure031_A\" outcome=\"Passed\"/><UnitTestResult testName=\"Closure031_A\" outcome=\"Passed\"/>");f.Report("windows",r=>r["tests"]!["Passed"]=2);},"did not pass exactly once");
[Test]public void UnexpectedCaseOutcomeFails()=>Reject(f=>{f.Trx("windows","<UnitTestResult testName=\"Closure031_A\" outcome=\"Error\"/>");f.Refresh("windows");},"Unsuccessful closure test");
[Test]public void FailedSummaryFails()=>Reject(f=>{f.Trx("windows","<UnitTestResult testName=\"Closure031_A\" outcome=\"Passed\"/>","Failed");f.Refresh("windows");},"summary");
[Test]public void ChangedCompilerSourceFails()=>Reject(f=>File.WriteAllText(Path.Combine(f.Root,"src/probe.cs"),"// changed\n"),"git exited");
[Test]public void UntrackedCompilerSourceFails()=>Reject(f=>File.WriteAllText(Path.Combine(f.Root,"src/extra.cs"),"// extra\n"),"input set changed");
 [Test]public void BorrowedRequirementCaseFails()=>Reject(f=>f.Claim["tests"]=new JsonArray("Closure032_A"),"does not match its requirement");
 [Test]public void CanonicalVerifiedRequiresTheBoundReference(){var f=new Fixture();f.Rows[0]!["status"]="Verified";f.Rows[0]!["evidence"]=new JsonArray("some old evidence");Assert.That(Assert.Throws<InvalidDataException>(()=>Requirements.ValidateVerified(f.Root,f.Rows))!.Message,Does.Contain("not the bound closure"));f.Rows[0]!["evidence"]=new JsonArray(ClosureEvidence.Ledger+"#/requirements/DOC-031");Assert.DoesNotThrow(()=>Requirements.ValidateVerified(f.Root,f.Rows));}
 [Test]public void CanonicalUnclaimedVerifiedRequirementFails(){var f=new Fixture();f.Rows.Add(new JsonObject{["id"]="DOC-032",["status"]="Verified",["evidence"]=new JsonArray("nonempty")});Assert.That(Assert.Throws<InvalidDataException>(()=>Requirements.ValidateVerified(f.Root,f.Rows))!.Message,Does.Contain("lacks a bound closure claim"));}
 [Test]public void DirtyCapturedCompilerInputFails()=>Reject(f=>f.Capture("windows",c=>c["files"]!["src/probe.cs"]=Data.Hash(System.Text.Encoding.UTF8.GetBytes("// different tested source\n"))),"Captured closure input changed");
 [Test]public void MissingCapturedInputFails()=>Reject(f=>f.Capture("windows",c=>c["files"]!.AsObject().Remove("src/probe.cs")),"Captured closure input set");
 [Test]public void ExtraCapturedInputFails()=>Reject(f=>f.Capture("windows",c=>c["files"]!["src/extra.cs"]=new string('a',64)),"Captured closure input set");
 [Test]public void CrLfCheckoutVariantPasses(){var f=new Fixture();string source=File.ReadAllText(Path.Combine(f.Root,"src/probe.cs")).Replace("\r\n","\n").Replace("\n","\r\n");f.Capture("windows",c=>c["files"]!["src/probe.cs"]=Data.Hash(System.Text.Encoding.UTF8.GetBytes(source)));f.Save();Assert.DoesNotThrow(()=>f.Validate());}
 [Test]public void UntrackedRootLockfileFails()=>Reject(f=>File.WriteAllText(Path.Combine(f.Root,"packages.lock.json"),"{}"),"input set changed");
 [Test]public void UntrackedExampleFails()=>Reject(f=>{Directory.CreateDirectory(Path.Combine(f.Root,"examples"));File.WriteAllText(Path.Combine(f.Root,"examples/runtime.md"),"changed runtime fixture");},"input set changed");
 [Test]public void TraversingEvidencePathFails()=>Reject(f=>f.Run("windows")["directory"]="../outside","archived");
 [Test]public void ChangedNormativeStatementFails()=>Reject(f=>f.Rows[0]!["requirement"]="DocForge shall do something different.","Stale normative binding");
}