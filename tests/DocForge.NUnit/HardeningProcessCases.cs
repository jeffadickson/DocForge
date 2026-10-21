using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class HardeningProcessCases
{
 [Test]public async Task FloodIsDrainedAndMarked(){var result=await Commands.Run(Suite.Root,ProcessRunner.Host,[typeof(Suite).Assembly.Location,"--process-fixture","flood"],captureCharacters:64);Assert.That(result.ExitCode,Is.Zero);Assert.That(result.OutputTruncated,Is.True);Assert.That(result.ErrorTruncated,Is.False);Assert.That(result.Output.Length,Is.LessThan(100));Assert.That(result.Output,Does.EndWith("[output truncated]"));Assert.That(result.Error,Does.Contain("err"));}
 [Test]public void InvalidTimeoutNeverLaunches()=>Assert.ThrowsAsync<ArgumentOutOfRangeException>(async()=>await Commands.Run(Suite.Root,"absent",[],timeoutSeconds:0));
 [Test]public void InvalidCaptureBudgetNeverLaunches()=>Assert.ThrowsAsync<ArgumentOutOfRangeException>(async()=>await Commands.Run(Suite.Root,"absent",[],captureCharacters:0));
 [Test]public void SleepTimesOut()=>Assert.ThrowsAsync<TimeoutException>(async()=>await Commands.Run(Suite.Root,ProcessRunner.Host,[typeof(Suite).Assembly.Location,"--process-fixture","sleep"],timeoutSeconds:1));
 [Test]public void CallerCancellationStaysCancellation(){using var token=new CancellationTokenSource(TimeSpan.FromMilliseconds(200));Assert.CatchAsync<OperationCanceledException>(async()=>await Commands.Run(Suite.Root,ProcessRunner.Host,[typeof(Suite).Assembly.Location,"--process-fixture","sleep"],token.Token,timeoutSeconds:30));}
 [Test]public void OversizedTimeoutNeverLaunches()=>Assert.ThrowsAsync<ArgumentOutOfRangeException>(async()=>await Commands.Run(Suite.Root,"absent",[],timeoutSeconds:int.MaxValue));
 [Test]public async Task InheritedPipesRemainUnderDeadline(){var p=new TestProject();string pid=Path.Combine(p.Root,"child.pid");var clock=System.Diagnostics.Stopwatch.StartNew();try{Assert.ThrowsAsync<TimeoutException>(async()=>await Commands.Run(Suite.Root,ProcessRunner.Host,[typeof(Suite).Assembly.Location,"--process-fixture","inherited-pipes",pid],timeoutSeconds:2));Assert.That(clock.Elapsed,Is.LessThan(TimeSpan.FromSeconds(15)));}finally{if(File.Exists(pid)){using var child=System.Diagnostics.Process.GetProcessById(int.Parse(File.ReadAllText(pid)));if(!child.HasExited){child.Kill(true);await child.WaitForExitAsync();}}}}
}
