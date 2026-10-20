using System.Text.Json;
namespace DocForge;
public static class PythonEnvironment
{
 public const string SupportedSphinx = "9.1.0";
 public static string Executable(ResolvedBuild build) {
  string path=Path.GetFullPath(build.Config.Python.Executable!,build.Directory);
  if(!File.Exists(path))throw new DocForgeException("DOC_PROCESS_LAUNCH",$"Configured Python executable does not exist: {path}",operational:true);
  return path;
 }
 public static string LockPath(ResolvedBuild build) => Path.GetFullPath(build.Config.Python.EnvironmentLock!,build.Directory);
 public static async Task<PythonProbe> ProbeAsync(ResolvedBuild build,TimeSpan timeout,CancellationToken token)
 {
  if(build.Config.Mode!="sphinx" || !build.Config.Python.Enabled)throw new DocForgeException("DOC_PYTHON_OPT_IN","Python probing requires explicit Sphinx mode.");
  string directory=Path.Combine(build.CacheRoot,"environment-probe"); Directory.CreateDirectory(directory);
  var result=await ExternalProcess.RunAsync(new(Executable(build),["-I","-c",ProbeCode],directory,timeout),token);
  if(result.Cancelled)throw new OperationCanceledException(token);
  if(result.TimedOut)throw new DocForgeException("DOC_BRIDGE_TIMEOUT","Python environment verification timed out.",operational:true);
  if(result.ExitCode!=0 || result.Truncated)throw new DocForgeException("DOC_PYTHON_PROBE","Python environment probe failed or exceeded its output budget.",operational:true);
  PythonProbe probe;
  try { probe=JsonSerializer.Deserialize<PythonProbe>(result.Output,ConfigurationJson.Options) ?? throw new JsonException("Empty probe response."); }
  catch(JsonException error) { throw new DocForgeException("DOC_PYTHON_PROTOCOL",error.Message,operational:true); }
  ValidateProbe(probe);
  return probe;
 }
 public static void ValidateProbe(PythonProbe probe)
 {
  if(string.IsNullOrWhiteSpace(probe.PythonVersion)||string.IsNullOrWhiteSpace(probe.Implementation)||probe.Distributions is null || probe.Distributions.Any(d=>d is null || !d.Integrity || string.IsNullOrWhiteSpace(d.Name) || string.IsNullOrWhiteSpace(d.Version)||string.IsNullOrWhiteSpace(d.PayloadFingerprint)||d.PayloadFingerprint.Length!=64||!d.PayloadFingerprint.All(Uri.IsHexDigit)) || probe.Distributions.Select(d=>d.Name).Distinct(StringComparer.Ordinal).Count()!=probe.Distributions.Count)throw new DocForgeException("DOC_PYTHON_INTEGRITY","Installed package payloads do not match their RECORD metadata.");
 }
 public static async Task<PythonLock> CreateAsync(ResolvedBuild build,string wheelhouse,CancellationToken token)
 {
  var probe=await ProbeAsync(build,TimeSpan.FromSeconds(build.Config.Python.TimeoutSeconds),token); var wheels=WheelArtifacts.Read(wheelhouse); var packages=new List<LockedDistribution>();
  foreach(var distribution in probe.Distributions.OrderBy(d=>d.Name,StringComparer.Ordinal)) {
   var matches=wheels.Where(w=>w.Name==distribution.Name && w.Version==distribution.Version && w.PayloadFingerprint==distribution.PayloadFingerprint).OrderBy(w=>w.File,StringComparer.Ordinal).ToArray();
   if(matches.Length==0)throw new DocForgeException("DOC_PYTHON_ARTIFACT",$"No matching wheel payload for {distribution.Name}=={distribution.Version}.");
   var wheel=matches[0]; packages.Add(new(distribution.Name,distribution.Version,distribution.PayloadFingerprint,wheel.Sha256,wheel.File,"wheelhouse:"+wheel.File));
  }
  var locked=new PythonLock { SchemaVersion=1,PythonVersion=probe.PythonVersion,Implementation=probe.Implementation,Distributions=packages };
  string path=LockPath(build); Directory.CreateDirectory(Path.GetDirectoryName(path)!); string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try { await File.WriteAllTextAsync(temporary,JsonSerializer.Serialize(locked,ConfigurationJson.Options)+"\n",token); File.Move(temporary,path,true); } finally { if(File.Exists(temporary))File.Delete(temporary); }
  return locked;
 }
 public static async Task<(PythonLock Lock,string Fingerprint)> VerifyAsync(ResolvedBuild build,TimeSpan timeout,CancellationToken token)
 {
  PythonLock locked;
  try { locked=JsonSerializer.Deserialize<PythonLock>(await File.ReadAllTextAsync(LockPath(build),token),ConfigurationJson.Options) ?? throw new JsonException("Empty environment lock."); }
  catch(Exception error) when(error is JsonException or FileNotFoundException) { throw new DocForgeException("DOC_PYTHON_LOCK",error.Message); }
  if(locked.SchemaVersion!=1 || locked.Distributions is null || locked.Distributions.Any(d=>d is null || new[]{d.Name,d.Version,d.ArtifactSha256,d.PayloadFingerprint,d.ArtifactFile,d.Provenance}.Any(string.IsNullOrWhiteSpace) || d.ArtifactSha256.Length!=64 || !d.ArtifactSha256.All(Uri.IsHexDigit) || d.PayloadFingerprint.Length!=64 || !d.PayloadFingerprint.All(Uri.IsHexDigit)) || locked.Distributions.Select(d=>d.Name).Distinct(StringComparer.Ordinal).Count()!=locked.Distributions.Count || string.IsNullOrWhiteSpace(locked.PythonVersion) || string.IsNullOrWhiteSpace(locked.Implementation))throw new DocForgeException("DOC_PYTHON_LOCK","Invalid environment lock.");
  var actual=await ProbeAsync(build,timeout,token);
  if(locked.PythonVersion!=actual.PythonVersion || locked.Implementation!=actual.Implementation || locked.Distributions.Count!=actual.Distributions.Count)throw new DocForgeException("DOC_PYTHON_MISMATCH","Python interpreter or installed distribution set differs from the lock.");
  foreach(var item in locked.Distributions) if(!actual.Distributions.Any(d=>d.Name==item.Name && d.Version==item.Version && d.PayloadFingerprint==item.PayloadFingerprint))throw new DocForgeException("DOC_PYTHON_MISMATCH",$"Installed distribution differs from lock: {item.Name}.");
  if(!actual.Distributions.Any(d=>d.Name=="sphinx" && d.Version==SupportedSphinx))throw new DocForgeException("DOC_SPHINX_VERSION",$"This bridge supports pinned Sphinx {SupportedSphinx}.");
  return (locked,RenderCache.HashText(JsonSerializer.Serialize(locked,ConfigurationJson.Options)));
 }
 public const string ProbeCode = """
import base64,concurrent.futures,csv,hashlib,importlib.metadata,io,json,platform,re,sys
def payload(path,digest):
    return bool(digest) and '..' not in path.split('/') and not path.endswith('.pyc') and '.data/scripts/' not in path and not ('.dist-info/' in path and path.rsplit('/',1)[-1] in ('RECORD','INSTALLER','REQUESTED','direct_url.json'))
def verify(item):
    distribution,row=item
    try:
        algorithm,expected=row[1].split('=',1)
        digest=hashlib.new(algorithm)
        with distribution.locate_file(row[0]).open('rb') as stream:
            for block in iter(lambda:stream.read(1024*1024),b''):digest.update(block)
        actual=base64.urlsafe_b64encode(digest.digest()).rstrip(b'=').decode('ascii')
        return actual==expected
    except (OSError,ValueError):return False
packages=[]
with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
    for distribution in importlib.metadata.distributions():
        name=re.sub(r'[-_.]+','-',distribution.metadata['Name']).lower()
        record=distribution.read_text('RECORD')
        rows=[] if record is None else [row for row in csv.reader(io.StringIO(record)) if len(row)>=2 and payload(row[0],row[1])]
        entries=sorted(row[0]+'='+row[1] for row in rows)
        integrity=record is not None and all(pool.map(verify,((distribution,row) for row in rows)))
        fingerprint=hashlib.sha256('\n'.join(entries).encode('utf-8')).hexdigest()
        packages.append(dict(name=name,version=distribution.version,payloadFingerprint=fingerprint,integrity=integrity))
print(json.dumps(dict(pythonVersion=platform.python_version(),implementation=sys.implementation.name,distributions=sorted(packages,key=lambda d:d['name'])),sort_keys=True))
""";
}
