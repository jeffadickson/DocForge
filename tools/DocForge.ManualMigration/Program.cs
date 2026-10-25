using DocForge;
using DocForge.ManualMigration;
using System.Text.Json;
if(args.Length is not (2 or 4)){Console.Error.WriteLine("Usage: DocForge.ManualMigration <repository> <new-destination> [<python> <wheelhouse>]");return 2;}
string repository=Path.GetFullPath(args[0]), destination=Path.GetFullPath(args[1]);
if(args.Length==4)
{
 var reference=await ReferenceBridge.BuildAsync(repository,destination,args[2],args[3],CancellationToken.None);
 var referenceDifferences=BridgeAcceptance.Check(repository,reference.OutputRoot);
 Console.WriteLine(JsonSerializer.Serialize(new{passed=referenceDifferences.Count==0,differences=referenceDifferences},ConfigurationJson.Options));
 return referenceDifferences.Count==0?0:1;
}
string config=PinnedManual.Materialize(repository,destination);
PinnedManual.VerifyApiInputs(repository,destination);
var build=ResolvedBuild.Load(destination,CommandLine.Parse(["build","--config",config]));
var result=await new BuildEngine().BuildAsync(build);
Console.WriteLine(JsonSerializer.Serialize(result,ConfigurationJson.Options));
if(!result.Success)return 1;
var differences=ManualAcceptance.Check(repository,build.OutputRoot);
Console.WriteLine(JsonSerializer.Serialize(new{passed=differences.Count==0,differences},ConfigurationJson.Options));
return differences.Count==0?0:1;
