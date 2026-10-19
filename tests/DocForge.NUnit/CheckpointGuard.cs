using System.Text.Json;
using NUnit.Framework;
namespace DocForge.NUnitTests;
[SetUpFixture]
public sealed class CheckpointGuard
{
 [OneTimeSetUp] public void EnforceSchedule()
 {
  string root=Environment.GetEnvironmentVariable("DOCFORGE_TEST_ROOT")??throw new InvalidOperationException("Use coverage-checkpoint.ps1.");
  int checkpoint=int.Parse(Environment.GetEnvironmentVariable("DOCFORGE_CHECKPOINT")??"0",System.Globalization.CultureInfo.InvariantCulture);
  if(checkpoint is not (50 or 100 or 150))throw new InvalidOperationException("Only checkpoints 50/100/150 may execute tests.");
  using var progress=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"iterations/runs/coverage-20261018/progress.json")));
  Assert.That(progress.RootElement.GetProperty("completed").GetInt32(),Is.EqualTo(checkpoint),"Checkpoint must match current iteration.");
 }
}
