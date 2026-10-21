using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class HardeningTimelineCases
{
 static string Fixture(){var p=new TestProject();var now=DateTimeOffset.UtcNow;foreach(string name in new[]{"requirements","documentation","evidence-index","audit","tests"}){p.Write("receipts/"+name+"-started.txt",now.ToString("O"));p.Write("receipts/"+name+"-finished.txt",now.AddSeconds(1).ToString("O"));}return Path.Combine(p.Root,"receipts");}
 [Test]public void CompleteReceiptsWriteSchedule(){string d=Fixture();JobTimeline.Write(d);var result=Data.Read(Path.Combine(d,"scheduling.json"));Assert.That(result["peakConcurrentChecks"]!.GetValue<int>(),Is.EqualTo(5));Assert.That(result["checks"]!.AsArray().Count,Is.EqualTo(5));}
 [Test]public void MissingReceiptFails(){string d=Fixture();File.Delete(Path.Combine(d,"tests-finished.txt"));Assert.That(Assert.Throws<InvalidDataException>(()=>JobTimeline.Read(d))!.Message,Does.Contain("tests-finished.txt"));}
 [Test]public void ReversedReceiptFails(){string d=Fixture();File.WriteAllText(Path.Combine(d,"tests-finished.txt"),DateTimeOffset.MinValue.ToString("O"));Assert.Throws<InvalidDataException>(()=>JobTimeline.Read(d));}
 [Test]public void MalformedReceiptFails(){string d=Fixture();File.WriteAllText(Path.Combine(d,"audit-started.txt"),"yesterday");Assert.Throws<InvalidDataException>(()=>JobTimeline.Read(d));}
 [Test]public void TouchingIntervalsAreNotConcurrent(){var t=DateTimeOffset.UtcNow;Assert.That(JobTimeline.Peak([new("a",t,t.AddSeconds(1)),new("b",t.AddSeconds(1),t.AddSeconds(2)),new("zero",t,t)]),Is.EqualTo(1));}
 [Test]public void EmptyTimelineHasNoConcurrency()=>Assert.That(JobTimeline.Peak([]),Is.Zero);
}
