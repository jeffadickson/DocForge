using System.Text.Json;
using System.Text.RegularExpressions;
namespace DocForge;
public static class BridgeEvidence
{
 public static async Task WriteAsync(ResolvedBuild build,string output,PythonLock environment,string fingerprint,ExternalResult process,InputSnapshot snapshot,CancellationToken token)
 {
  string directory=Path.Combine(output,"_docforge"); Directory.CreateDirectory(directory);
  var pages=Directory.EnumerateFiles(output,"*.html",SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToArray();
  var targets=new List<string>(); var references=new List<string>();
  foreach(string file in pages) {
   string route=PathRules.Portable(Path.GetRelativePath(output,file)),html=await File.ReadAllTextAsync(file,token);
   foreach(Match id in Regex.Matches(html,"\\bid=['\"]([^'\"]+)['\"]"))targets.Add("html:id:"+route+"#"+System.Net.WebUtility.HtmlDecode(id.Groups[1].Value));
   foreach(Match href in Regex.Matches(html,"<a\\b[^>]*\\bhref=['\"]([^'\"]+)['\"]",RegexOptions.IgnoreCase))references.Add(route+"|"+System.Net.WebUtility.HtmlDecode(href.Groups[1].Value));
  }
  var assets=Directory.EnumerateFiles(output,"*",SearchOption.AllDirectories).Select(p=>PathRules.Portable(Path.GetRelativePath(output,p))).Where(p=>!p.EndsWith(".html",StringComparison.OrdinalIgnoreCase) && !p.StartsWith("_docforge/",StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray();
  var semantics=new PublishedSemantics("sphinx",RenderCache.HashText(snapshot.Digest()+fingerprint),pages.Select(p=>PathRules.Portable(Path.GetRelativePath(output,p))).ToArray(),targets.Order(StringComparer.Ordinal).ToArray(),references.Order(StringComparer.Ordinal).ToArray(),[],assets,build.Config.Strict?[]:["DOC_BRIDGE_DIAGNOSTICS_UNSTRUCTURED"]);
  await File.WriteAllTextAsync(Path.Combine(directory,"build.json"),JsonSerializer.Serialize(semantics,ConfigurationJson.Options),token);
  var publicEvidence=new { schemaVersion=1,builder="sphinx",sphinxVersion=PythonEnvironment.SupportedSphinx,environment.PythonVersion,environment.Implementation,environmentFingerprint=fingerprint,rawExitCode=process.ExitCode,process.Truncated,process.Redacted,scope="Bridge output evidence only; not native compatibility proof." };
  await File.WriteAllTextAsync(Path.Combine(directory,"bridge.json"),JsonSerializer.Serialize(publicEvidence,ConfigurationJson.Options),token);
  var privateEvidence=new { publicEvidence,executable=PythonEnvironment.Executable(build),environmentLock=PythonEnvironment.LockPath(build) };
  Directory.CreateDirectory(build.CacheRoot);
  await File.WriteAllTextAsync(Path.Combine(build.CacheRoot,"last-bridge.json"),JsonSerializer.Serialize(privateEvidence,ConfigurationJson.Options),token);
 }
}
