using NUnit.Framework;
using DocForge.Tests;
using System.Text.Json;
namespace DocForge.NUnitTests;
public sealed class ReviewPublication
{
 [TestCase(false)][TestCase(true)]public async Task RecoveryHandlesBeforeAndAfterInstallation(bool installed)
 {
  var p=new TestProject();Assert.That((await p.Build()).Success,Is.True);string old=p.OutputHashes();
  using var transaction=new OutputTransaction(p.Output);string backup=p.Output+".docforge-backup-"+Guid.NewGuid().ToString("N");
  PublicationRecovery.Prepare(new(1,p.Output,transaction.StageRoot,backup,true));
  if(installed){Directory.Move(p.Output,backup);Directory.Move(transaction.StageRoot,p.Output);File.WriteAllText(Path.Combine(p.Output,"index.html"),"new complete generation");}
  PublicationRecovery.Recover(p.Output);
  if(installed)Assert.That(p.ReadOutput("index.html"),Is.EqualTo("new complete generation"));else Assert.That(p.OutputHashes(),Is.EqualTo(old));
  Assert.That(Directory.Exists(backup),Is.False);Assert.That(Directory.Exists(transaction.StageRoot),Is.False);
 }
 [Test]public void ReplacedOutputLinkCannotDiscardBackup()
 {
  var p=new TestProject();string other=Path.Combine(p.Root,"other"),backup=p.Output+".docforge-backup-"+Guid.NewGuid().ToString("N"),stage=p.Output+".docforge-stage-"+Guid.NewGuid().ToString("N");
  foreach(string dir in new[]{other,backup,stage}){Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,OutputTransaction.Marker),"{\"schemaVersion\":1,\"engine\":\"DocForge\"}");}
  try{Directory.CreateSymbolicLink(p.Output,other);}catch(Exception e)when(e is UnauthorizedAccessException or IOException){Assert.Ignore("Filesystem link privilege unavailable: "+e.Message);return;}
  PublicationRecovery.Prepare(new(1,p.Output,stage,backup,true));
  Assert.That(()=>PublicationRecovery.Recover(p.Output),Throws.TypeOf<DocForgeException>());Assert.That(Directory.Exists(backup),Is.True);Assert.That(Directory.Exists(stage),Is.True);
 }
 [Test]public async Task RestartRestoresOldOutputBeforeNextFailedBuild()
 {
  var p=new TestProject();Assert.That((await p.Build()).Success,Is.True);string original=p.OutputHashes();
  using var transaction=new OutputTransaction(p.Output);
  string backup=p.Output+".docforge-backup-"+Guid.NewGuid().ToString("N");
  var intent=new PublicationIntent(1,p.Output,transaction.StageRoot,backup,true);
  string code="import os,json,sys\nintent=json.loads(sys.argv[1])\nwith open(sys.argv[2],'w') as f:\n json.dump(intent,f); f.flush(); os.fsync(f.fileno())\nos.rename(intent['output'],intent['backup'])\nos._exit(17)";
  var child=await ProcessRunner.Run("python",p.Root,["-c",code,JsonSerializer.Serialize(intent,ConfigurationJson.Options),PublicationRecovery.Journal(p.Output)]);
  Assert.That(child.ExitCode,Is.EqualTo(17));Assert.That(Directory.Exists(p.Output),Is.False);
  p.Write("docs/index.md","# Home\n\n[missing](xref:std:label:missing)");
  Assert.That((await p.Build()).Success,Is.False);Assert.That(p.OutputHashes(),Is.EqualTo(original));
  Assert.That(File.Exists(PublicationRecovery.Journal(p.Output)),Is.False);
 }
 [Test]public void RecoveryRejectsUnrelatedSibling()
 {
  var p=new TestProject();p.Write("unrelated/sentinel","keep");
  var intent=new PublicationIntent(1,p.Output,Path.Combine(p.Root,"unrelated"),p.Output+".docforge-backup-"+Guid.NewGuid().ToString("N"),false);
  File.WriteAllText(PublicationRecovery.Journal(p.Output),JsonSerializer.Serialize(intent,ConfigurationJson.Options));
  Assert.That(()=>PublicationRecovery.Recover(p.Output),Throws.TypeOf<DocForgeException>());Assert.That(File.ReadAllText(Path.Combine(p.Root,"unrelated/sentinel")),Is.EqualTo("keep"));
 }
}
