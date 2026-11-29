using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
namespace DocForge;

public sealed record DoxygenParam(string Name, string Type, string Description);
public sealed record DoxygenSymbol(
 string Id,
 string Kind,
 string QualifiedName,
 string Signature,
 string Brief,
 string Detailed,
 string File,
 int Line,
 string Language,
 IReadOnlyList<DoxygenParam> Parameters,
 IReadOnlyList<RequirementTrace> RequirementTraces);

public static class DoxygenApiPages
{
 private static readonly Regex ReqTag = new(@"@req\[\s*(?<kind>impl|verify|formal|refines)\s+(?<id>[A-Za-z][A-Za-z0-9_.-]*)(?:@(?<ver>v?\d+))?[^\]]*\]", RegexOptions.Compiled | RegexOptions.IgnoreCase);
 private static readonly Regex DoxyReqTag = new(@"(?:@|\\)(?<tag>satisfies|verifies|proves|refines)\s+(?<id>[A-Za-z][A-Za-z0-9_.-]*)(?:@(?<ver>v?\d+))?", RegexOptions.Compiled | RegexOptions.IgnoreCase);

 public static (IReadOnlyList<DoxygenSymbol> Symbols, string[] XmlFiles) Extract(
  ResolvedBuild build,
  InputSnapshot snapshot,
  DiagnosticBag diagnostics)
 {
  if (build.Config.Doxygen is not { } options) return ([], []);
  string xmlDir = PathRules.Canonical(Path.GetFullPath(options.XmlDirectory, build.Directory));
  var xmlFiles = snapshot.Files.Keys
   .Where(f => PathRules.Contains(xmlDir, f) && f.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
   .Order(StringComparer.Ordinal)
   .ToArray();

  var symbols = new List<DoxygenSymbol>();
  var seen = new HashSet<string>(StringComparer.Ordinal);
  var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 16 * 1024 * 1024 };

  foreach (string file in xmlFiles)
  {
   if (Path.GetFileName(file).Equals("index.xml", StringComparison.OrdinalIgnoreCase)) continue;
   try
   {
    using var reader = XmlReader.Create(new StringReader(snapshot.ReadText(file)), settings);
    var doc = XDocument.Load(reader);
    foreach (var compound in doc.Root?.Elements("compounddef") ?? [])
    {
     string cKind = (string?)compound.Attribute("kind") ?? "class";
     string cId = (string?)compound.Attribute("id") ?? "";
     string cName = compound.Element("compoundname")?.Value.Trim() ?? cId;
     string cLang = NormalizeLang((string?)compound.Attribute("language"), options.Domain);
     var loc = compound.Element("location");
     string cFile = (string?)loc?.Attribute("file") ?? PathRules.Portable(Path.GetRelativePath(build.Directory, file));
     int cLine = int.TryParse((string?)loc?.Attribute("line"), out int cl) ? cl : 1;
     string cBrief = Flatten(compound.Element("briefdescription"));
     string cDetailed = Flatten(compound.Element("detaileddescription"));
     var cTraces = ExtractTraces(cBrief + "\n" + cDetailed);

     if (!string.IsNullOrWhiteSpace(cId) && seen.Add(cId))
     {
      symbols.Add(new(cId, cKind, cName, $"{cKind} {cName}", cBrief, cDetailed, cFile, cLine, cLang, [], cTraces));
     }

     foreach (var member in compound.Elements("sectiondef").Elements("memberdef"))
     {
      string mId = (string?)member.Attribute("id") ?? "";
      if (string.IsNullOrWhiteSpace(mId) || !seen.Add(mId)) continue;
      string mKind = (string?)member.Attribute("kind") ?? "function";
      string mName = member.Element("name")?.Value.Trim() ?? mId;
      string qualified = cKind is "file" ? mName : $"{cName}::{mName}";
      string typeText = Flatten(member.Element("type"));
      string argsText = member.Element("argsstring")?.Value.Trim() ?? "";
      string defText = member.Element("definition")?.Value.Trim() ?? "";
      string sig = !string.IsNullOrWhiteSpace(defText) ? (defText + argsText).Trim() : $"{typeText} {qualified}{argsText}".Trim();
      var mLoc = member.Element("location");
      string mFile = (string?)mLoc?.Attribute("file") ?? cFile;
      int mLine = int.TryParse((string?)mLoc?.Attribute("line"), out int ml) ? ml : cLine;
      string mBrief = Flatten(member.Element("briefdescription"));
      string mDetailed = Flatten(member.Element("detaileddescription"));
      var mTraces = ExtractTraces(mBrief + "\n" + mDetailed);

      var paramDocs = new Dictionary<string, string>(StringComparer.Ordinal);
      foreach (var pItem in member.Descendants("parameteritem"))
      {
       string? pName = pItem.Descendants("parametername").FirstOrDefault()?.Value.Trim();
       string pDesc = Flatten(pItem.Element("parameterdescription"));
       if (!string.IsNullOrWhiteSpace(pName)) paramDocs[pName] = pDesc;
      }
      var parameters = new List<DoxygenParam>();
      foreach (var p in member.Elements("param"))
      {
       string pType = Flatten(p.Element("type"));
       string pName = p.Element("declname")?.Value.Trim() ?? p.Element("defname")?.Value.Trim() ?? "";
       parameters.Add(new(pName, pType, paramDocs.GetValueOrDefault(pName, "")));
      }
      symbols.Add(new(mId, mKind, qualified, sig, mBrief, mDetailed, mFile, mLine, cLang, parameters, mTraces));
     }
    }
   }
   catch (XmlException e)
   {
    diagnostics.Add(new("DOC_DOXYGEN_XML", $"Invalid Doxygen XML '{Path.GetFileName(file)}': {e.Message}", Source: new(PathRules.Portable(Path.GetRelativePath(build.Directory, file)), 1, 1)));
   }
  }
  return (symbols.OrderBy(s => s.QualifiedName, StringComparer.Ordinal).ThenBy(s => s.Id, StringComparer.Ordinal).ToArray(), xmlFiles);
 }

 /// <summary>Builds a native DocForge API reference page from captured Doxygen XML with parameter tables and ReqForge requirement traces.</summary>
 /// <satisfies id="DF-API-002@v1" />
 public static (DocPage Page, IReadOnlyList<DoxygenSymbol> Symbols)? Create(
  ResolvedBuild build,
  InputSnapshot snapshot,
  DiagnosticBag diagnostics,
  IReadOnlyDictionary<string, RequirementAuditItem>? requirements = null,
  (IReadOnlyList<DoxygenSymbol> Symbols, string[] XmlFiles)? preExtracted = null)
 {
  if (build.Config.Doxygen is not { } options) return null;
  string relative = PathRules.Portable(options.Output);
  if (!relative.EndsWith(".md", StringComparison.Ordinal) || relative.StartsWith('_'))
   throw new DocForgeException("DOC_DOXYGEN_OUTPUT", "Doxygen output must be a portable Markdown page path outside reserved routes.");
  _ = PathRules.Confined(build.SourceRoot, relative);
  var (ordered, xmlFiles) = preExtracted ?? Extract(build, snapshot, diagnostics);
  var sb = new StringBuilder();
  sb.AppendLine($"# {options.Title}").AppendLine();
  sb.AppendLine($"Generated natively from Doxygen XML (`{ordered.Count}` symbols, domain `{options.Domain}`).").AppendLine();

  if (ordered.Count > 0)
  {
   sb.AppendLine("## Symbol Index {#native-symbol-index}").AppendLine();
   sb.AppendLine("| Symbol | Kind | Summary |");
   sb.AppendLine("| --- | --- | --- |");
   foreach (var s in ordered)
   {
    string anchor = AnchorFor(s.Id);
    sb.AppendLine($"| [{EscapeCell(s.QualifiedName)}](#{anchor}) | `{EscapeCell(s.Kind)}` | {EscapeCell(s.Brief)} |");
   }
   sb.AppendLine();
  }

  foreach (var s in ordered)
  {
   string anchor = AnchorFor(s.Id);
   sb.AppendLine($"## {EscapeHeading(s.QualifiedName)} {{#{anchor}}}").AppendLine();
   sb.AppendLine($"~~~{s.Language}");
   sb.AppendLine(s.Signature);
   sb.AppendLine("~~~").AppendLine();
   if (!string.IsNullOrWhiteSpace(s.Brief)) sb.AppendLine(s.Brief).AppendLine();
   if (!string.IsNullOrWhiteSpace(s.Detailed) && !string.Equals(s.Detailed, s.Brief, StringComparison.Ordinal))
    sb.AppendLine(s.Detailed).AppendLine();
   if (s.Parameters.Count > 0)
   {
    sb.AppendLine("| Parameter | Type | Description |");
    sb.AppendLine("| --- | --- | --- |");
    foreach (var p in s.Parameters)
     sb.AppendLine($"| `{EscapeCell(p.Name)}` | `{EscapeCell(p.Type)}` | {EscapeCell(p.Description)} |");
    sb.AppendLine();
   }
   foreach (var trace in s.RequirementTraces)
   {
    string label = trace.Version is { Length: > 0 } ? $"{trace.Id}@{trace.Version}" : trace.Id;
    string tierBadge = requirements is not null && requirements.TryGetValue(trace.Id, out var reqItem)
     ? $" <span class=\"req-tier {RequirementEngine.TierCssClass(reqItem.Tier)}\">{reqItem.Tier}</span>"
     : "";
    sb.AppendLine($"<div class=\"api-requirement\" data-req-kind=\"{HtmlRenderer.Escape(trace.Kind)}\" data-req-id=\"{HtmlRenderer.Escape(trace.Id)}\"><span class=\"req-badge req-{HtmlRenderer.Escape(trace.Kind)}\">{HtmlRenderer.Escape(trace.Kind)}</span> <code>{HtmlRenderer.Escape(label)}</code>{tierBadge}</div>").AppendLine();
    if (requirements is not null && requirements.ContainsKey(trace.Id))
     sb.AppendLine($"[Requirement {EscapeCell(trace.Id)}](xref:req:item:{Uri.EscapeDataString(trace.Id)})").AppendLine();
   }
   sb.AppendLine($"- **Defined in:** `{s.File}:{s.Line}`").AppendLine();
  }

  var page = MarkdownFrontend.Parse(relative, Path.Combine(build.SourceRoot, relative), sb.ToString(), diagnostics);
  page.Route = UrlPaths.RouteFor(relative);
  page.Dependencies.Clear();
  foreach (string dep in xmlFiles) page.Dependencies.Add(dep);
  foreach (var s in ordered)
  {
   string anchor = AnchorFor(s.Id);
   string kind = s.Kind is "function" ? "func" : s.Kind;
   page.LocalSymbols.Add(new(options.Domain, kind, s.QualifiedName, anchor, s.QualifiedName, new(s.File, Math.Max(1, s.Line), 1)));
  }
  return (page, ordered);
 }

 private static string AnchorFor(string id) => "doxy-" + RenderCache.HashText(id)[..20];

 private static string NormalizeLang(string? raw, string domain) => (raw ?? domain).Trim().ToLowerInvariant() switch
 {
  "c++" or "cpp" => "cpp",
  "c" => "c",
  "systemverilog" or "verilog" or "sv" => "systemverilog",
  "rust" => "rust",
  "python" => "python",
  "c#" or "csharp" => "csharp",
  _ => "cpp"
 };

 private static string Flatten(XElement? element)
 {
  if (element is null) return "";
  string raw = string.Concat(element.DescendantNodes().OfType<XText>().Select(t => t.Value));
  return Regex.Replace(raw, @"\s+", " ").Trim();
 }

 private static IReadOnlyList<RequirementTrace> ExtractTraces(string text)
 {
  var traces = new List<RequirementTrace>();
  foreach (Match m in ReqTag.Matches(text))
   traces.Add(new(m.Groups["kind"].Value.ToLowerInvariant(), m.Groups["id"].Value, m.Groups["ver"].Success ? m.Groups["ver"].Value : null, null));
  foreach (Match m in DoxyReqTag.Matches(text))
  {
   string kind = m.Groups["tag"].Value.ToLowerInvariant() switch
   {
    "satisfies" => "impl",
    "verifies" => "verify",
    "proves" => "formal",
    _ => "refines"
   };
   traces.Add(new(kind, m.Groups["id"].Value, m.Groups["ver"].Success ? m.Groups["ver"].Value : null, null));
  }
  return traces.DistinctBy(t => (t.Kind, t.Id)).ToArray();
 }

 private static string EscapeCell(string value) => value.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
 private static string EscapeHeading(string value) => value.Replace("\\", "\\\\").Replace("#", "\\#").Replace("{", "\\{").Replace("}", "\\}");
}
