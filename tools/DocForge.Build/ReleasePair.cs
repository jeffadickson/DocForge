using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
namespace DocForge.Build;
public sealed record PackageIdentity([property:System.Text.Json.Serialization.JsonPropertyName("version")]string Version,[property:System.Text.Json.Serialization.JsonPropertyName("sourceRevision")]string SourceRevision,[property:System.Text.Json.Serialization.JsonPropertyName("sha256")]string Sha256,[property:System.Text.Json.Serialization.JsonPropertyName("path")]string Path);
public static class ReleasePair
{
 public const string Baseline="2c98fc8f7709c742e9401b557fc78af9687fad6a";
 public static PackageIdentity Inspect(string path,string expectedHash,string version,string source)
 {
  Data.Require(Regex.IsMatch(source,@"\A[0-9a-fA-F]{40}\z"),"A full source revision is required");Data.Require(Data.HashFile(path)==expectedHash,"Package SHA-256 mismatch");
  using var zip=ZipFile.OpenRead(path);var specs=zip.Entries.Where(e=>e.FullName.EndsWith(".nuspec",StringComparison.Ordinal)).ToArray();Data.Require(specs.Length==1&&specs[0].Length<=1024*1024,"Invalid package metadata");using var stream=specs[0].Open();var xml=XDocument.Load(stream);var metadata=xml.Root!.Elements().Single(e=>e.Name.LocalName=="metadata");
  Data.Require(metadata.Elements().Single(e=>e.Name.LocalName=="id").Value=="DocForge.Cli"&&metadata.Elements().Single(e=>e.Name.LocalName=="version").Value==version,"Unexpected package identity/version");Data.Require((string?)metadata.Elements().Single(e=>e.Name.LocalName=="repository").Attribute("commit")==source,"Package source revision mismatch");return new(version,source,expectedHash,path);
 }
 public static void ValidatePair(PackageIdentity a,PackageIdentity b)=>Data.Require(a.Version!=b.Version&&a.Sha256!=b.Sha256&&a.SourceRevision!=b.SourceRevision,"Two distinct versions, packages and source revisions are required");
 public static string Confined(string root,string relative)
 {
  Data.Require(!relative.Contains('\\')&&!Path.IsPathRooted(relative),"Unsafe archived path");string portable=relative.EndsWith('/')?relative[..^1]:relative;var segments=portable.Split('/');foreach(string segment in segments){Data.Require(!segment.EndsWith(' ')&&!segment.EndsWith('.'),"Ambiguous archived name");Data.Require(!segment.Any(c=>c<32||new[]{'<','>',':','"','|','?','*'}.Contains(c)),"Invalid portable archived name");Data.Require(!Regex.IsMatch(segment.Split('.')[0],@"\A(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant),"Reserved archived name");}Data.Require(!segments.Any(s=>s is "" or "." or ".."),"Unsafe archived path segment");string path=Path.GetFullPath(relative,root);Data.Require(path.StartsWith(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal),"Unsafe archived path");return path;
 }
 public static void VerifyPayload(string tools,PackageIdentity package)
 {
  var installed=Data.Files(System.IO.Path.Combine(tools,".store/docforge.cli",package.Version)).Where(p=>System.IO.Path.GetFileName(p)=="DocForge.Cli.dll").ToArray();Data.Require(installed.Length==1,"Cannot identify installed tool payload");string directory=System.IO.Path.GetDirectoryName(installed[0])!;
  using var zip=ZipFile.OpenRead(package.Path);var mains=zip.Entries.Where(e=>e.FullName.EndsWith("/DocForge.Cli.dll",StringComparison.Ordinal)).ToArray();Data.Require(mains.Length==1,"Cannot identify packaged CLI payload");string prefix=mains[0].FullName[..(mains[0].FullName.LastIndexOf('/')+1)];
  var targets=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var entry in zip.Entries.Where(e=>e.Name.Length>0&&e.FullName.StartsWith(prefix,StringComparison.Ordinal))){Data.Require(((entry.ExternalAttributes>>16)&0xF000)!=0xA000,"Package payload contains a link");string path=Confined(directory,entry.FullName[prefix.Length..]);Data.Require(targets.Add(path),"Duplicate package payload target");using var stream=entry.Open();Data.Require(File.Exists(path)&&Data.HashFile(path)==Data.HashStream(stream),"Installed payload differs from immutable package: "+entry.FullName);}
 }
 public static SortedDictionary<string,string> Authored(string project)=>new(Data.Files(project).Where(p=>!new[]{"_site",".docforge"}.Contains(Data.Relative(project,p).Split('/')[0])&&!p.EndsWith(".docforge.lock",StringComparison.Ordinal)).ToDictionary(p=>Data.Relative(project,p),Data.HashFile),StringComparer.Ordinal);
 public static async Task Execute(string root,string directory,string baseline,int jobs)
 {
  Data.Require(jobs>0,"Jobs must be positive");directory=Path.GetFullPath(directory);Data.Require(!Directory.Exists(directory),"Acceptance directory already exists");Directory.CreateDirectory(directory);
  var steps=new List<object>();var stages=new List<object>();var packages=new List<PackageIdentity>();string outcome="failed";string? error=null;
  async Task<string> Run(string cwd,string executable,string[] args,IReadOnlyDictionary<string,string>? environment=null){try{var r=await Commands.Run(cwd,executable,args,environment:environment);lock(steps)steps.Add(new{command=new[]{executable}.Concat(args),exitCode=r.ExitCode,stdout=r.Output,stderr=r.Error,stdoutTruncated=r.OutputTruncated,stderrTruncated=r.ErrorTruncated});return r.Output.Trim();}catch(Exception e){lock(steps)steps.Add(new{command=new[]{executable}.Concat(args),failure=e.Message});throw;}}
  try{
   Data.Require(Commands.Git(root,"status","--porcelain").Length==0,"Candidate source must be a clean committed worktree");string candidate=Commands.Git(root,"rev-parse","HEAD");baseline=Commands.Git(root,"rev-parse","--verify","--end-of-options",baseline+"^{commit}");Data.Require(candidate!=baseline,"Baseline and candidate revisions must differ");
   string feed=Path.Combine(directory,"feed");Directory.CreateDirectory(feed);var sources=new List<(string Path,string Revision)>();
   foreach(var (name,revision) in new[]{("baseline-source",baseline),("candidate-source",candidate)}){
    string source=Path.Combine(directory,name);Directory.CreateDirectory(source);using var memory=new MemoryStream(Commands.GitBytes(root,"archive","--format=zip",revision));using var zip=new ZipArchive(memory);
    foreach(var entry in zip.Entries){string target=Confined(source,entry.FullName);Data.Require(((entry.ExternalAttributes>>16)&0xF000)!=0xA000,"Source archive contains a link");if(entry.Name.Length==0)Directory.CreateDirectory(target);else{Directory.CreateDirectory(Path.GetDirectoryName(target)!);entry.ExtractToFile(target);}}
    sources.Add((source,revision));
   }
   // Two isolated source trees may compile concurrently, but share one explicit CPU budget.
   int packWorkers=jobs>1?2:1,packCores=Math.Max(1,jobs/packWorkers);
   await Parallel.ForEachAsync(sources,new ParallelOptions{MaxDegreeOfParallelism=packWorkers},async(source,_)=>{await Run(source.Path,"dotnet",["pack","src/DocForge.Cli/DocForge.Cli.csproj","-c","Release","--disable-build-servers",$"-m:{packCores}","-o",feed,"-p:RepositoryCommit="+source.Revision,"-p:SourceRevisionId="+source.Revision]);});
   foreach(string path in Directory.GetFiles(feed,"*.nupkg").Order(StringComparer.Ordinal)){using var zip=ZipFile.OpenRead(path);using var spec=zip.Entries.Single(e=>e.FullName.EndsWith(".nuspec",StringComparison.Ordinal)).Open();var metadata=XDocument.Load(spec).Root!.Elements().Single(e=>e.Name.LocalName=="metadata");packages.Add(Inspect(path,Data.HashFile(path),metadata.Elements().Single(e=>e.Name.LocalName=="version").Value,(string)metadata.Elements().Single(e=>e.Name.LocalName=="repository").Attribute("commit")!));}
   Data.Require(packages.Count==2,"Expected exactly two packages");var a=packages.Single(p=>p.SourceRevision==baseline);var b=packages.Single(p=>p.SourceRevision==candidate);ValidatePair(a,b);packages=[a,b];
   string config=Path.Combine(directory,"nuget.config"),tools=Path.Combine(directory,"installed-tool"),project=Path.Combine(directory,"authored-project");File.WriteAllText(config,"<configuration><packageSources><clear/></packageSources></configuration>");Directory.CreateDirectory(project);string shim=Path.Combine(tools,OperatingSystem.IsWindows()?"docforge.exe":"docforge");SortedDictionary<string,string>? authored=null;
   for(int i=0;i<3;i++){
    var package=i==1?b:a;var args=new List<string>{"tool",i==0?"install":"update","DocForge.Cli","--tool-path",tools,"--configfile",config,"--add-source",feed,"--no-http-cache","--version",package.Version};if(i==2)args.Add("--allow-downgrade");await Run(directory,"dotnet",args.ToArray(),new Dictionary<string,string>{{"NUGET_PACKAGES",Path.Combine(directory,"nuget-cache")}});VerifyPayload(tools,package);
    Data.Require(await Run(project,shim,["--version"])==package.Version,"Installed runtime version mismatch");if(i==0)await Run(project,shim,["init"]);authored??=Authored(project);Data.Require(authored.SequenceEqual(Authored(project)),"Authored bytes changed during upgrade/rollback");
    var first=JsonNode.Parse(await Run(project,shim,["build","--strict","--diagnostics","json"]))!;var warm=JsonNode.Parse(await Run(project,shim,["build","--strict","--diagnostics","json"]))!;Data.Require(Data.Text(first["outcome"])=="success"&&first["cacheHits"]!.GetValue<int>()==0&&warm["cacheHits"]!.GetValue<int>()==warm["pages"]!.GetValue<int>(),"Expected cold cross-version rebuild and complete same-version reuse");
    var receipt=Data.Read(Path.Combine(project,"_site/_docforge/receipt.json"));var manifest=Data.Read(Path.Combine(project,".docforge/cache/render-manifest.json"));Data.Require(Data.Text(receipt["engine"])==package.Version&&Data.Text(manifest["engine"])==package.Version,"Publication/cache engine mismatch");
    await Preview(project,shim);Data.Require(authored.SequenceEqual(Authored(project)),"Authored bytes changed during build/preview");stages.Add(new{installedPayloadVerified=true,action=new[]{"install-A","upgrade-B","rollback-A"}[i],version=package.Version,firstBuild=first,warmBuild=warm,preview="HTTP 200, authored content verified; process terminated after probe",authoredSha256=authored,publishedEngine=package.Version,cacheEngine=package.Version});
   }
   foreach(var package in packages)Data.Require(Data.HashFile(package.Path)==package.Sha256,"Package bytes changed during acceptance");outcome="passed";
  }catch(Exception e){error=e.ToString();throw;}
  finally{Data.Write(Path.Combine(directory,"acceptance.json"),new{schemaVersion=1,outcome,platform=System.Runtime.InteropServices.RuntimeInformation.OSDescription,steps,packages,stages,error,scope="Controlled native schema-1 development-candidate compatibility; no claim for arbitrary or released version pairs."});}
 }
 static async Task Preview(string project,string shim)
 {
  var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();int port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();
  var start=new ProcessStartInfo(shim){WorkingDirectory=project,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true};foreach(string arg in new[]{"serve","--port",port.ToString(System.Globalization.CultureInfo.InvariantCulture),"--diagnostics","json"})start.ArgumentList.Add(arg);
  using var process=Process.Start(start)!;var errors=process.StandardError.ReadToEndAsync();Task? drain=null;
  try{
   using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(30));string? url=null;
   while(await process.StandardOutput.ReadLineAsync(timeout.Token) is {} line){var e=JsonNode.Parse(line)!;if(Data.Text(e["type"])=="ready"){url=Data.Text(e["payload"]!["url"]);break;}}
   Data.Require(url is not null,"Preview stopped before readiness");drain=process.StandardOutput.ReadToEndAsync();using var handler=new HttpClientHandler{UseProxy=false};using var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(10)};using var response=await client.GetAsync(url,timeout.Token);Data.Require(response.StatusCode==HttpStatusCode.OK&&(await response.Content.ReadAsStringAsync(timeout.Token)).Contains("Example manual",StringComparison.Ordinal),"Preview did not serve authored manual");
  }finally{if(!process.HasExited)process.Kill(true);await process.WaitForExitAsync();await errors;if(drain is not null)await drain;}
 }
}
