using System.Diagnostics;
namespace DocForge;
public sealed class SphinxBridge
{
 public async Task<BuildResult> BuildAsync(ResolvedBuild build,Action<string>? log,CancellationToken token)
 {
  var elapsed=Stopwatch.StartNew(); TimeSpan total=TimeSpan.FromSeconds(build.Config.Python.TimeoutSeconds);
  var verified=await PythonEnvironment.VerifyAsync(build,total,token);
  var snapshot=InputSnapshot.Capture(build,token);
  using var publication=new OutputTransaction(build.OutputRoot);
  string doctrees=Path.Combine(build.CacheRoot,"sphinx-doctrees"); Directory.CreateDirectory(doctrees);
  var arguments=new List<string> { "-I","-B","-m","sphinx","-b","html","-N","-d",doctrees };
  if(build.Config.Strict)arguments.AddRange(["-n","-W","--keep-going"]);
  arguments.Add(build.SourceRoot); arguments.Add(publication.StageRoot);
  TimeSpan remaining=total-elapsed.Elapsed;
  if(remaining<=TimeSpan.Zero)throw new DocForgeException("DOC_BRIDGE_TIMEOUT","Bridge verification exhausted the build timeout.",operational:true);
  var result=await ExternalProcess.RunAsync(new(PythonEnvironment.Executable(build),arguments,build.Directory,remaining,log,SensitiveValues:StreamingRedactor.EnvironmentSecrets()),token);
  if(result.Cancelled)throw new OperationCanceledException(token);
  if(result.TimedOut)return new(false,[new("DOC_BRIDGE_TIMEOUT","Sphinx exceeded the configured build timeout.")],0,Outcome:"operational-failure",RawExitCode:result.ExitCode);
  if(result.ExitCode!=0)return new(false,[new("DOC_SPHINX_FAILED","Sphinx failed under the requested warning policy. See stderr for its original diagnostics.")],0,Outcome:result.ExitCode is 1 or 2 ? "content-failure" : "operational-failure",RawExitCode:result.ExitCode);
  await SiteAssets.WriteAsync(publication.StageRoot,token);
  await BridgeEvidence.WriteAsync(build,publication.StageRoot,verified.Lock,verified.Fingerprint,result,snapshot,token);
  await ArtifactManifest.WriteAsync(publication.StageRoot,token); snapshot.Verify(build,token); publication.Publish(token);
  int pages=Directory.EnumerateFiles(build.OutputRoot,"*.html",SearchOption.AllDirectories).Count();
  return new(true,[],pages,Outcome:"success",RawExitCode:result.ExitCode);
 }
}
