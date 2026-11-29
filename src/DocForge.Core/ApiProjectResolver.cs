using System.Xml;
using System.Xml.Linq;
namespace DocForge;

public sealed record ResolvedProjectSources(
 IReadOnlyList<string> Sources,
 IReadOnlyList<string> DefineConstants,
 string? LanguageVersion);

public static class ApiProjectResolver
{
 /// <summary>Deterministically discovers C# compile sources and preprocessor constants from SDK-style project files without executing MSBuild.</summary>
 /// <satisfies id="DF-API-001@v1" />
 public static ResolvedProjectSources Discover(string projectFile, string buildDirectory, string outputRoot, string cacheRoot)
 {
  string canonicalProject = PathRules.Canonical(Path.GetFullPath(projectFile, buildDirectory));
  if (PathRules.Contains(outputRoot, canonicalProject) || PathRules.Contains(cacheRoot, canonicalProject))
   throw new DocForgeException("DOC_API_OVERLAP", "API project files cannot be in output or cache.");
  if (!File.Exists(canonicalProject))
   throw new DocForgeException("DOC_API_INPUT", $"Missing API project: {projectFile}");

  string projectDir = Path.GetDirectoryName(canonicalProject)!;
  var defines = new List<string>();
  string? langVersion = null;
  bool enableDefaultCompile = true;
  var explicitIncludes = new List<string>();
  var explicitRemoves = new List<string>();

  try
  {
   using var reader = XmlReader.Create(canonicalProject, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4 * 1024 * 1024 });
   var doc = XDocument.Load(reader);
   var root = doc.Root ?? throw new DocForgeException("DOC_API_PROJECT", $"Empty project file: {projectFile}");
   foreach (var prop in root.Descendants())
   {
    string name = prop.Name.LocalName;
    if (name == "EnableDefaultCompileItems" && bool.TryParse(prop.Value.Trim(), out bool flag)) enableDefaultCompile = flag;
    else if (name == "LangVersion" && !string.IsNullOrWhiteSpace(prop.Value)) langVersion = prop.Value.Trim();
    else if (name == "DefineConstants" && !string.IsNullOrWhiteSpace(prop.Value))
    {
     foreach (string part in prop.Value.Split([';', ',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
      if (!part.StartsWith("$(") && Microsoft.CodeAnalysis.CSharp.SyntaxFacts.IsValidIdentifier(part)) defines.Add(part);
    }
    else if (name == "Compile")
    {
     if (prop.Attribute("Include")?.Value is { Length: > 0 } inc)
      explicitIncludes.AddRange(inc.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
     if (prop.Attribute("Remove")?.Value is { Length: > 0 } rem)
      explicitRemoves.AddRange(rem.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
   }
  }
  catch (XmlException e)
  {
   throw new DocForgeException("DOC_API_PROJECT", $"Invalid project XML in {projectFile}: {e.Message}");
  }

  var sources = new HashSet<string>(PathRules.Comparison == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
  if (enableDefaultCompile)
  {
   foreach (string file in PathRules.SourceFiles(projectDir))
   {
    if (!file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) continue;
    string rel = PathRules.Portable(Path.GetRelativePath(projectDir, file));
    string[] segments = rel.Split('/');
    if (segments.Any(s => s.Equals("bin", StringComparison.OrdinalIgnoreCase) || s.Equals("obj", StringComparison.OrdinalIgnoreCase) || s.StartsWith('.'))) continue;
    if (MatchesAny(rel, explicitRemoves)) continue;
    if (PathRules.Contains(outputRoot, file) || PathRules.Contains(cacheRoot, file)) continue;
    sources.Add(file);
   }
  }
  foreach (string pattern in explicitIncludes)
  {
   if (pattern.Contains('*')) continue;
   string candidate = PathRules.Canonical(Path.GetFullPath(pattern, projectDir));
   if (File.Exists(candidate) && candidate.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && !PathRules.Contains(outputRoot, candidate) && !PathRules.Contains(cacheRoot, candidate))
    sources.Add(candidate);
  }
  return new(sources.Order(StringComparer.Ordinal).ToArray(), defines.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(), langVersion);
 }

 private static bool MatchesAny(string relativePath, IReadOnlyList<string> patterns)
 {
  foreach (string raw in patterns)
  {
   string p = PathRules.Portable(raw);
   if (string.Equals(relativePath, p, StringComparison.OrdinalIgnoreCase)) return true;
   if (p.EndsWith("/**/*.cs", StringComparison.OrdinalIgnoreCase))
   {
    string prefix = p[..^"/**/*.cs".Length].TrimEnd('/') + "/";
    if (relativePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true;
   }
   else if (p.EndsWith("/*.cs", StringComparison.OrdinalIgnoreCase))
   {
    string prefix = p[..^"/*.cs".Length].TrimEnd('/') + "/";
    if (relativePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && !relativePath[prefix.Length..].Contains('/')) return true;
   }
  }
  return false;
 }
}
