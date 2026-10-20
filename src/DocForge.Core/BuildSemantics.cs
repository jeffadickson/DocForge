using System.Text.Json;
using System.Text.Json.Serialization;
namespace DocForge;
public sealed record PublishedSemantics(string Builder, string SourceDigest, IReadOnlyList<string> Pages, IReadOnlyList<string> Targets, IReadOnlyList<string> References, IReadOnlyList<string> Navigation, IReadOnlyList<string> Assets, IReadOnlyList<string> Diagnostics);
public sealed record ExpectedManual
{
 [JsonRequired] public int SchemaVersion { get; init; }
 [JsonRequired] public string Builder { get; init; } = "";
 [JsonRequired] public string[] Pages { get; init; } = [];
 [JsonRequired] public string[] Targets { get; init; } = [];
 [JsonRequired] public string[] References { get; init; } = [];
 [JsonRequired] public string[] Navigation { get; init; } = [];
 [JsonRequired] public string[] Assets { get; init; } = [];
 [JsonRequired] public string[] Diagnostics { get; init; } = [];
 public IReadOnlyDictionary<string,string> Omissions { get; init; } = new Dictionary<string,string>();
}
public sealed record ManualComparison(bool Passed, string Builder, IReadOnlyList<string> Differences, string Scope = "Explicit expected manifest; no byte-equivalence or blanket compatibility claim.");
public static class BuildSemantics
{
 public static async Task WriteAsync(string output, IReadOnlyList<DocPage> pages, IReadOnlyDictionary<string,AssetEntry> assets, IReadOnlyList<NavigationItem> navigation, IReadOnlyList<Diagnostic> diagnostics, InputSnapshot snapshot, CancellationToken token)
 {
  var actual = new PublishedSemantics("native", snapshot.Digest(), pages.Select(p=>p.Route).Order(StringComparer.Ordinal).ToArray(),
   pages.SelectMany(p=>p.Headings.Select(h=>"std:label:"+p.RelativePath+"#"+h.Id).Concat(p.LocalSymbols.Select(s=>s.Domain+":"+s.Kind+":"+s.Name))).Order(StringComparer.Ordinal).ToArray(),
   pages.SelectMany(p=>p.Links.Select(l=>p.Route+"|"+l.Node.Url)).Order(StringComparer.Ordinal).ToArray(),
   navigation.Select(n=>n.Page.Route).ToArray(), assets.Values.Select(a=>a.Route).Order(StringComparer.Ordinal).ToArray(), diagnostics.Select(d=>d.Code).Order(StringComparer.Ordinal).ToArray());
  await File.WriteAllTextAsync(Path.Combine(output,"_docforge","build.json"),JsonSerializer.Serialize(actual,ConfigurationJson.Options),token);
 }
 public static void ValidateExpected(ExpectedManual expected)
 {
  if (new[] { expected.Pages,expected.Targets,expected.References,expected.Navigation,expected.Assets,expected.Diagnostics }.Any(a=>a is null || a.Any(string.IsNullOrWhiteSpace)) || expected.Omissions is null) throw new DocForgeException("DOC_MANIFEST_SCHEMA","Expected categories require nonnull arrays of nonempty strings and an omissions object.");
  if(new[]{expected.Pages,expected.Targets,expected.References,expected.Navigation,expected.Assets,expected.Diagnostics}.Any(values=>values.Distinct(StringComparer.Ordinal).Count()!=values.Length))throw new DocForgeException("DOC_MANIFEST_SCHEMA","Expected manifest categories cannot contain duplicate entries.");
  if(expected.SchemaVersion!=1 || expected.Builder is not ("native" or "sphinx"))throw new DocForgeException("DOC_MANIFEST_SCHEMA","Expected manifest requires schemaVersion 1 and a native/sphinx builder.");
 }
 public static ManualComparison Compare(ExpectedManual expected, PublishedSemantics actual)
 {
  ValidateExpected(expected);
  var differences = new List<string>();
  if (expected.SchemaVersion != 1) differences.Add("Expected manifest schemaVersion must be 1.");
  if (expected.Builder != actual.Builder) differences.Add($"Builder mismatch: expected {expected.Builder}, observed {actual.Builder}. Bridge success cannot establish native coverage.");
  if (expected.Omissions.Any(x=>string.IsNullOrWhiteSpace(x.Value))) differences.Add("Every explicit omission requires a reason.");
  void Set(string category,IEnumerable<string> wanted,IEnumerable<string> seen) {
   var a=wanted.ToHashSet(StringComparer.Ordinal); var b=seen.Where(x=>!expected.Omissions.ContainsKey(category+":"+x)).ToHashSet(StringComparer.Ordinal);
   differences.AddRange(a.Except(b).Order(StringComparer.Ordinal).Select(x=>$"Missing {category}: {x}"));
   differences.AddRange(b.Except(a).Order(StringComparer.Ordinal).Select(x=>$"Unexpected {category}: {x}"));
  }
  Set("page",expected.Pages,actual.Pages); Set("target",expected.Targets,actual.Targets); Set("reference",expected.References,actual.References); Set("asset",expected.Assets,actual.Assets); Set("diagnostic",expected.Diagnostics,actual.Diagnostics);
  var observed=new HashSet<string>(actual.Pages.Select(x=>"page:"+x).Concat(actual.Targets.Select(x=>"target:"+x)).Concat(actual.References.Select(x=>"reference:"+x)).Concat(actual.Assets.Select(x=>"asset:"+x)).Concat(actual.Diagnostics.Select(x=>"diagnostic:"+x)),StringComparer.Ordinal);
  foreach(string omission in expected.Omissions.Keys.Where(x=>!observed.Contains(x)).Order(StringComparer.Ordinal))differences.Add("Unused omission: "+omission);
  if (!expected.Navigation.SequenceEqual(actual.Navigation,StringComparer.Ordinal)) differences.Add("Navigation order differs.");
  return new(differences.Count==0,actual.Builder,differences);
 }
 public static async Task<ManualComparison> BuildAndCompareAsync(ResolvedBuild build,string expectation,CancellationToken token)
 {
  ExpectedManual expected;
  try { expected=JsonSerializer.Deserialize<ExpectedManual>(await File.ReadAllTextAsync(expectation,token),ConfigurationJson.Options) ?? throw new System.Text.Json.JsonException("Empty expected manifest."); }
  catch(JsonException e) { throw new DocForgeException("DOC_MANIFEST_SCHEMA",e.Message); }
  ValidateExpected(expected);
  var result=await new BuildEngine().BuildAsync(build,token);
  if (!result.Success) return new(false,build.Config.Mode,["Build failed; previous published output is not acceptance evidence for this attempt."]);
  var actual=JsonSerializer.Deserialize<PublishedSemantics>(await File.ReadAllTextAsync(Path.Combine(build.OutputRoot,"_docforge","build.json"),token),ConfigurationJson.Options) ?? throw new DocForgeException("DOC_MANIFEST_EMPTY","Published semantics are missing.");
  return Compare(expected,actual);
 }
}
