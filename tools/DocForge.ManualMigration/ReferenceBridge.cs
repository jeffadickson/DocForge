using System.Text.Json;
namespace DocForge.ManualMigration;

/// <summary>Runs the original pinned manual in an explicitly supplied, wheel-backed Sphinx environment.</summary>
public static class ReferenceBridge
{
 /// <summary>Verifies all visible aliases of installed modules against their pinned source bytes.</summary>
 public static void VerifyInstalledExtension(string destination,string python)
 {
  // Isolated Python imports installed packages, not the adjacent source directory.
  // Bind that runtime extension to the same exact bytes used by AutoAPI and the native migration.
  string environment=Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(python)))!;
  foreach(string module in new[]{"__init__.py","extension.py","utils.py"})
  {
   var installed=Directory.GetFiles(environment,module,SearchOption.AllDirectories).Where(p=>PathRules.Portable(p).EndsWith("/site-packages/notfound/"+module,StringComparison.Ordinal)).ToArray();
   byte[] expected=File.ReadAllBytes(Path.Combine(destination,"notfound",module));
   // Standard Linux virtual environments expose lib through a lib64 alias.
   // Duplicate paths are harmless only when every visible payload matches the pin.
   if(installed.Length==0||installed.Any(path=>!File.ReadAllBytes(path).AsSpan().SequenceEqual(expected)))throw new InvalidDataException("Installed extension differs from pinned source: "+module);
  }
 }
 public static async Task<ResolvedBuild> BuildAsync(string repository,string destination,string python,string wheels,CancellationToken token)
 {
  PinnedManual.Materialize(repository,destination,false);
  VerifyInstalledExtension(destination,python);
  // Upstream's local LICENSE badge target is not published by Sphinx by default.
  File.Copy(Path.Combine(destination,"LICENSE"),Path.Combine(destination,"docs/LICENSE"));
  File.AppendAllText(Path.Combine(destination,"docs/conf.py"),"\n# Migration adaptation: publish the original local license badge target.\nhtml_extra_path = ['LICENSE']\n");
  string config=Path.Combine(destination,"docforge.json");
  File.WriteAllText(config,JsonSerializer.Serialize(new{schemaVersion=1,mode="sphinx",source="docs",output="_site",cache=".docforge/cache",includeRoots=new[]{"notfound"},python=new{enabled=true,executable=Path.GetFullPath(python),environmentLock="python.lock.json",timeoutSeconds=300}},ConfigurationJson.Options));
  var build=ResolvedBuild.Load(destination,CommandLine.Parse(["build","--config",config]));
  await PythonEnvironment.CreateAsync(build,wheels,token);
  using var log=File.CreateText(Path.Combine(destination,"bridge.log"));
  var result=await new SphinxBridge().BuildAsync(build,line=>{lock(log){log.WriteLine(line);log.Flush();}},token);
  File.WriteAllText(Path.Combine(destination,"result.json"),JsonSerializer.Serialize(result,ConfigurationJson.Options));
  if(!result.Success)throw new InvalidOperationException("Pinned manual bridge failed; see bridge.log and result.json.");
  return build;
 }
}
