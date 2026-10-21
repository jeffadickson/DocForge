using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class HardeningReportCases
{
 static string Fixture(string results,string summary="<ResultSummary outcome=\"Completed\"/>"){var p=new TestProject();string d=Path.Combine(p.Root,"evidence");p.Write("evidence/inputs.json","{\"sourceParent\":\"fixture\",\"files\":{}}");p.Write("evidence/results.trx","<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\"><Results>"+results+"</Results>"+summary+"</TestRun>");return d;}
 [Test]public void EmptySuiteFails()=>Assert.That(Verification.Report(Fixture("")),Is.EqualTo(1));
 [Test]public void CounterMismatchFails()=>Assert.That(Verification.Report(Fixture("<UnitTestResult outcome=\"Passed\"/>","<ResultSummary outcome=\"Completed\"><Counters total=\"2\"/></ResultSummary>")),Is.EqualTo(1));
 [Test]public void DuplicateExecutionIdentityFails(){string d=Fixture("<UnitTestResult outcome=\"Passed\" executionId=\"same\"/><UnitTestResult outcome=\"Passed\" executionId=\"same\"/>");Assert.Throws<InvalidDataException>(()=>Verification.Report(d));}
 [Test]public void NestedFixtureTrxIsIgnored(){string d=Fixture("<UnitTestResult outcome=\"Passed\"/>");Data.Write(Path.Combine(d,"test-work/results.trx"),new{notTrx=true});Assert.That(Verification.Report(d),Is.Zero);}
 [Test]public void DtdIsRejected(){string d=Fixture("");File.WriteAllText(Path.Combine(d,"results.trx"),"<!DOCTYPE TestRun [<!ENTITY x 'value'>]><TestRun>&x;</TestRun>");Assert.Throws<System.Xml.XmlException>(()=>Verification.Report(d));}
 [Test]public void SkipEvidenceRetainsReason(){string d=Fixture("<UnitTestResult outcome=\"Passed\"/><UnitTestResult outcome=\"NotExecuted\" testName=\"optional\"><Output><ErrorInfo><Message>Explicit opt-in required</Message></ErrorInfo></Output></UnitTestResult>");Assert.That(Verification.Report(d),Is.Zero);Assert.That(Data.Text(Data.Read(Path.Combine(d,"verification.json"))["skips"]![0]!["reason"]),Is.EqualTo("Explicit opt-in required"));}
 [TestCase("error")][TestCase("timeout")][TestCase("aborted")][TestCase("inconclusive")][TestCase("passedButRunAborted")][TestCase("notRunnable")][TestCase("disconnected")][TestCase("warning")][TestCase("inProgress")][TestCase("pending")]
 public void AbnormalSummaryCounterFails(string name){string d=Fixture("<UnitTestResult outcome=\"Passed\"/>","<ResultSummary outcome=\"Completed\"><Counters total=\"1\" passed=\"1\" "+name+"=\"1\"/></ResultSummary>");Assert.That(Verification.Report(d),Is.EqualTo(1));}
 [Test]public void UnexpectedResultElementFails(){string d=Fixture("<UnitTestResult outcome=\"Passed\"/><Unexpected outcome=\"Failed\"/>");Assert.Throws<InvalidDataException>(()=>Verification.Report(d));}
 [Test]public void MalformedSummaryCounterFails(){string d=Fixture("<UnitTestResult outcome=\"Passed\"/>","<ResultSummary outcome=\"Completed\"><Counters error=\"bad\"/></ResultSummary>");Assert.That(Verification.Report(d),Is.EqualTo(1));}
 [Test]public void AdapterZeroSkipCounterUsesActualResults(){string d=Fixture("<UnitTestResult outcome=\"Passed\"/><UnitTestResult outcome=\"NotExecuted\"/>","<ResultSummary outcome=\"Completed\"><Counters total=\"2\" executed=\"1\" passed=\"1\" notExecuted=\"0\"/></ResultSummary>");Assert.That(Verification.Report(d),Is.Zero);Assert.That(Data.Read(Path.Combine(d,"verification.json"))["tests"]!["NotExecuted"]!.GetValue<int>(),Is.EqualTo(1));Assert.That(Data.Text(Data.Read(Path.Combine(d,"verification.json"))["reportedNotExecuted"]),Is.EqualTo("0"));}
 [Test]public void IncorrectNonzeroSkipCounterFails(){string d=Fixture("<UnitTestResult outcome=\"Passed\"/><UnitTestResult outcome=\"NotExecuted\"/>","<ResultSummary outcome=\"Completed\"><Counters total=\"2\" executed=\"1\" passed=\"1\" notExecuted=\"3\"/></ResultSummary>");Assert.That(Verification.Report(d),Is.EqualTo(1));}
}
