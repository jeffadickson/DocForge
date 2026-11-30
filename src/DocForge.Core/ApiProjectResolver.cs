using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
namespace DocForge;

public sealed record ResolvedProjectSources(
 IReadOnlyList<string> Sources,
 IReadOnlyList<string> DefineConstants,
 string? LanguageVersion,
 bool ImplicitUsings = false,
 bool NullableEnable = false,
 string? AssetsFile = null);

public static class ApiProjectResolver
{
 /// <summary>Deterministically discovers C# compile sources, implicit usings, preprocessor constants, and NuGet assets from SDK-style project files without executing MSBuild.</summary>
 /// <satisfies id="DF-API-001@v1" />
 public static ResolvedProjectSources Discover(string projectFile, string buildDirectory, string outputRoot, string cacheRoot)
 {
  string canonicalProject = PathRules.Canonical(Path.GetFullPath(projectFile, buildDirectory));
  if (PathRules.Contains(outputRoot, canonicalProject) || PathRules.Contains(cacheRoot, canonicalProject))
   throw new DocForgeException("DOC_API_OVERLAP", "API project files cannot be in output or cache.");
  if (!File.Exists(canonicalProject))
   throw new DocForgeException("DOC_API_INPUT", $"Missing API project: {projectFile}");

  string projectDir = Path.GetDirectoryName(canonicalProject)!;
  string projectName = Path.GetFileNameWithoutExtension(canonicalProject);
  var defines = new List<string>();
  string? langVersion = null;
  bool enableDefaultCompile = true;
  bool implicitUsings = false;
  bool nullableEnable = false;
  var explicitIncludes = new List<string>();
  var explicitRemoves = new List<string>();

  var xmlFiles = new List<string>();
  string? probeDir = projectDir;
  for (int depth = 0; depth < 5 && probeDir is not null; depth++)
  {
   string props = Path.Combine(probeDir, "Directory.Build.props");
   if (File.Exists(props)) xmlFiles.Insert(0, props);
   probeDir = Path.GetDirectoryName(probeDir);
  }
  xmlFiles.Add(canonicalProject);

  foreach (string xmlPath in xmlFiles)
  {
   try
   {
    using var reader = XmlReader.Create(xmlPath, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4 * 1024 * 1024 });
    var doc = XDocument.Load(reader);
    var root = doc.Root ?? throw new DocForgeException("DOC_API_PROJECT", $"Empty project file: {projectFile}");
    foreach (var prop in root.Descendants())
    {
     string name = prop.Name.LocalName;
     if (name == "EnableDefaultCompileItems" && bool.TryParse(prop.Value.Trim(), out bool flag)) enableDefaultCompile = flag;
     else if (name == "ImplicitUsings" && prop.Value.Trim().Equals("enable", StringComparison.OrdinalIgnoreCase)) implicitUsings = true;
     else if (name == "Nullable" && prop.Value.Trim().Equals("enable", StringComparison.OrdinalIgnoreCase)) nullableEnable = true;
     else if (name == "LangVersion" && !string.IsNullOrWhiteSpace(prop.Value)) langVersion = prop.Value.Trim();
     else if (name == "DefineConstants" && !string.IsNullOrWhiteSpace(prop.Value))
     {
      foreach (string part in prop.Value.Split([';', ',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
       if (!part.StartsWith("$(") && Microsoft.CodeAnalysis.CSharp.SyntaxFacts.IsValidIdentifier(part)) defines.Add(part);
     }
     else if (name == "Compile" && string.Equals(xmlPath, canonicalProject, StringComparison.Ordinal))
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
    throw new DocForgeException("DOC_API_PROJECT", $"Invalid project XML in {Path.GetFileName(xmlPath)}: {e.Message}");
   }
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

  string? assetsFile = FindAssetsFile(projectDir, projectName, outputRoot, cacheRoot);
  return new(sources.Order(StringComparer.Ordinal).ToArray(), defines.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(), langVersion, implicitUsings, nullableEnable, assetsFile);
 }

 public static IReadOnlyList<string> ResolveRuntimeAndNuGetReferences(IEnumerable<string> assetsJsonPayloads)
 {
  var resolved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

  // 1. Add managed .NET BCL assemblies from the current runtime directory.
  string? bclDir = Path.GetDirectoryName(typeof(object).Assembly.Location);
  if (bclDir is not null && Directory.Exists(bclDir))
  {
   foreach (string dll in Directory.EnumerateFiles(bclDir, "*.dll").Order(StringComparer.Ordinal))
   {
    string name = Path.GetFileName(dll);
    if (name.StartsWith("System.", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase) || name.Equals("netstandard.dll", StringComparison.OrdinalIgnoreCase) || name.Equals("mscorlib.dll", StringComparison.OrdinalIgnoreCase))
    {
     if (IsManagedAssembly(dll)) resolved.TryAdd(name, dll);
    }
   }
  }

  // 2. Add NuGet compile assemblies from project.assets.json payloads.
  foreach (string payload in assetsJsonPayloads)
  {
   try
   {
    using var doc = JsonDocument.Parse(payload);
    var root = doc.RootElement;
    var packageFolders = new List<string>();
    if (root.TryGetProperty("packageFolders", out var pf) && pf.ValueKind == JsonValueKind.Object)
     foreach (var p in pf.EnumerateObject()) if (Directory.Exists(p.Name)) packageFolders.Add(p.Name);

    var libPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    if (root.TryGetProperty("libraries", out var libs) && libs.ValueKind == JsonValueKind.Object)
    {
     foreach (var lib in libs.EnumerateObject())
     {
      if (lib.Value.TryGetProperty("path", out var lp) && lp.ValueKind == JsonValueKind.String && lp.GetString() is { Length: > 0 } p)
       libPaths[lib.Name] = p;
     }
    }

    if (root.TryGetProperty("targets", out var targets) && targets.ValueKind == JsonValueKind.Object)
    {
     var tfm = targets.EnumerateObject().FirstOrDefault();
     if (tfm.Value.ValueKind == JsonValueKind.Object)
     {
      foreach (var pkg in tfm.Value.EnumerateObject())
      {
       if (!libPaths.TryGetValue(pkg.Name, out var relPkgDir)) continue;
       if (!pkg.Value.TryGetProperty("compile", out var compile) || compile.ValueKind != JsonValueKind.Object) continue;
       foreach (var item in compile.EnumerateObject())
       {
        if (!item.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
        foreach (string folder in packageFolders)
        {
         string full = Path.Combine(folder, relPkgDir, item.Name.Replace('/', Path.DirectorySeparatorChar));
         if (File.Exists(full) && IsManagedAssembly(full))
         {
          resolved[Path.GetFileName(full)] = full;
          break;
         }
        }
       }
      }
     }
    }
   }
   catch (JsonException) { }
  }

  return resolved.OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase).Select(kv => kv.Value).ToArray();
 }

 private static string? FindAssetsFile(string projectDir, string projectName, string outputRoot, string cacheRoot)
 {
  var candidates = new List<string> { Path.Combine(projectDir, "obj", "project.assets.json") };
  string? dir = projectDir;
  for (int i = 0; i < 4 && dir is not null; i++)
  {
   candidates.Add(Path.Combine(dir, "build", "obj", projectName, "project.assets.json"));
   dir = Path.GetDirectoryName(dir);
  }
  foreach (string c in candidates)
  {
   if (!File.Exists(c)) continue;
   string canon = PathRules.Canonical(Path.GetFullPath(c));
   if (!PathRules.Contains(outputRoot, canon) && !PathRules.Contains(cacheRoot, canon))
    return canon;
  }
  return null;
 }

 private static bool IsManagedAssembly(string path)
 {
  try
  {
   using var stream = File.OpenRead(path);
   using var pe = new System.Reflection.PortableExecutable.PEReader(stream);
   return pe.HasMetadata;
  }
  catch { return false; }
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
