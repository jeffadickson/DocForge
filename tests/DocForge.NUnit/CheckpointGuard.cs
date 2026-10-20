using System.Text.Json;
using NUnit.Framework;
namespace DocForge.NUnitTests;
[SetUpFixture]
public sealed class CheckpointGuard
{
 [OneTimeSetUp] public void EnforceSchedule()
 {
  string root=Environment.GetEnvironmentVariable("DOCFORGE_TEST_ROOT")??throw new InvalidOperationException("Use coverage-checkpoint.ps1.");
  if(Environment.GetEnvironmentVariable("DOCFORGE_VERIFICATION")=="1"){
   if(Environment.GetEnvironmentVariable("DOCFORGE_RUN_DIR")!="independent")throw new InvalidOperationException("Independent verification must not replace historical checkpoint evidence.");
   if(!Directory.Exists(Path.Combine(root,"src")))throw new InvalidOperationException("A repository source root is required.");
   return;
  }
  int checkpoint=int.Parse(Environment.GetEnvironmentVariable("DOCFORGE_CHECKPOINT")??"0",System.Globalization.CultureInfo.InvariantCulture);
  string run=Environment.GetEnvironmentVariable("DOCFORGE_RUN_DIR")??"iterations/runs/coverage-20261018";
  int maximum=run=="iterations/runs/evolution-20261019"?300:150;
  if(checkpoint<50 || checkpoint>maximum || checkpoint%50!=0)throw new InvalidOperationException("Only the current scheduled test checkpoint may execute tests.");
  using var progress=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,run,"progress.json")));
  Assert.That(progress.RootElement.GetProperty("completed").GetInt32(),Is.EqualTo(checkpoint),"Checkpoint must match current iteration.");
 }
}
