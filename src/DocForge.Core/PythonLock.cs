using System.IO.Compression;
using System.Text;
using System.Text.Json.Serialization;
namespace DocForge;
public sealed record PythonDistribution(string Name, string Version, string PayloadFingerprint, bool Integrity);
public sealed record PythonProbe(string PythonVersion, string Implementation, IReadOnlyList<PythonDistribution> Distributions);
public sealed record LockedDistribution(string Name, string Version, string PayloadFingerprint, string ArtifactSha256, string ArtifactFile, string Provenance);
public sealed record PythonLock
{
 [JsonRequired] public int SchemaVersion { get; init; }
 [JsonRequired] public string PythonVersion { get; init; } = "";
 [JsonRequired] public string Implementation { get; init; } = "";
 [JsonRequired] public IReadOnlyList<LockedDistribution> Distributions { get; init; } = [];
}
public sealed record WheelArtifact(string Name, string Version, string PayloadFingerprint, string Sha256, string File);
public static class WheelArtifacts
{
 public static string Normalize(string name) => System.Text.RegularExpressions.Regex.Replace(name, "[-_.]+", "-").ToLowerInvariant();
 public static bool Payload(string path,string hash) => hash.Length > 0 && !path.Split('/').Contains("..") && !path.EndsWith(".pyc",StringComparison.Ordinal) && !path.Contains(".data/scripts/",StringComparison.Ordinal)
  && !(path.Contains(".dist-info/",StringComparison.Ordinal) && Path.GetFileName(path) is "RECORD" or "INSTALLER" or "REQUESTED" or "direct_url.json");
 private static IEnumerable<string[]> Csv(string text)
 {
  var row=new List<string>(); var cell=new StringBuilder(); bool quoted=false;
  for(int i=0;i<text.Length;i++) {
   char c=text[i];
   if(c=='"') { if(quoted && i+1<text.Length && text[i+1]=='"') { cell.Append('"'); i++; } else quoted=!quoted; }
   else if(!quoted && c==',') { row.Add(cell.ToString()); cell.Clear(); }
   else if(!quoted && c is '\r' or '\n') { if(c=='\r' && i+1<text.Length && text[i+1]=='\n')i++; row.Add(cell.ToString()); cell.Clear(); if(row.Any(x=>x.Length>0))yield return row.ToArray(); row.Clear(); }
   else cell.Append(c);
  }
  if(quoted)throw new DocForgeException("DOC_WHEEL_RECORD","Unclosed wheel RECORD CSV field.");
  if(cell.Length>0 || row.Count>0) { row.Add(cell.ToString()); yield return row.ToArray(); }
 }
 public static IReadOnlyList<WheelArtifact> Read(string directory)
 {
  if(!Directory.Exists(directory))throw new DocForgeException("DOC_WHEELHOUSE_MISSING","A wheelhouse is required to create an artifact-backed Python lock.");
  var artifacts=new List<WheelArtifact>();
  foreach(string file in Directory.EnumerateFiles(directory,"*.whl").Order(StringComparer.Ordinal)) {
   using var zip=ZipFile.OpenRead(file);
   var metadata=zip.Entries.SingleOrDefault(e=>e.FullName.EndsWith(".dist-info/METADATA",StringComparison.Ordinal)) ?? throw new DocForgeException("DOC_WHEEL_METADATA","Wheel metadata is missing.");
   var record=zip.Entries.SingleOrDefault(e=>e.FullName.EndsWith(".dist-info/RECORD",StringComparison.Ordinal)) ?? throw new DocForgeException("DOC_WHEEL_RECORD","Wheel RECORD is missing.");
   using var metadataReader=new StreamReader(metadata.Open()); string meta=metadataReader.ReadToEnd();
   string Field(string name)=>meta.Split('\n').FirstOrDefault(l=>l.StartsWith(name+": ",StringComparison.Ordinal))?[(name.Length+2)..].Trim() ?? throw new DocForgeException("DOC_WHEEL_METADATA",$"Missing wheel {name}.");
   using var recordReader=new StreamReader(record.Open()); var entries=Csv(recordReader.ReadToEnd()).Where(r=>r.Length>=2 && Payload(r[0],r[1])).Select(r=>r[0]+"="+r[1]).Order(StringComparer.Ordinal);
   artifacts.Add(new(Normalize(Field("Name")),Field("Version"),RenderCache.HashText(string.Join("\n",entries)),RenderCache.Hash(File.ReadAllBytes(file)),Path.GetFileName(file)));
  }
  return artifacts;
 }
}
