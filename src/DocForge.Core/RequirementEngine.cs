using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace DocForge;

public sealed record RequirementAnchor(
 string Kind,
 string File,
 int Line,
 string Symbol,
 string Language,
 string? DocSummary = null);

public sealed record RequirementAuditItem(
 string Id,
 string Version,
 string Title,
 string Statement,
 string Status,
 string? Parent,
 IReadOnlyList<string> Tags,
 string? Verification,
 string SourceFile,
 int SourceLine,
 string NormativeSha256,
 string Tier,
 string? RequiredTier,
 IReadOnlyList<string> Staleness,
 double? CoveragePercent,
 IReadOnlyList<RequirementAnchor> Anchors,
 IReadOnlyList<string> Children);

public sealed record RequirementAuditSummary(
 int Total,
 int T4Proven,
 int T3Witnessed,
 int T2Executed,
 int T1Claimed,
 int T0Untraced,
 int Waived,
 int Stale,
 int OrphanTraces,
 string? MinTier,
 bool PolicyPassed,
 string? SealFormat,
 int SealSignatures);

public sealed record RequirementAuditResult(
 DocPage Page,
 IReadOnlyList<RequirementAuditItem> Items,
 IReadOnlyDictionary<string, RequirementAuditItem> ById,
 RequirementAuditSummary Summary,
 IReadOnlyList<string> OrphanTraces);

public static class RequirementEngine
{
 private static readonly Regex MdHeader = new(@"^#{2,6}\s+r?\[(?<id>[A-Za-z][A-Za-z0-9_.-]*)(?:@(?<ver>v?\d+))?\]\s+(?<title>.+?)\s*$", RegexOptions.Compiled);
 private static readonly Regex MdCommentMeta = new(@"^<!--\s*(?<key>[a-zA-Z_]+)\s*:\s*(?<val>.*?)\s*-->$", RegexOptions.Compiled);
 private static readonly Regex RstReq = new(@"^\.\.\s+(?:req|requirement)::\s+(?<title>.+?)\s*$", RegexOptions.Compiled);

 /// <summary>Parses normative requirement specifications, merges ReqForge closure/DSSE evidence, enforces policy gates, and emits the audit register page.</summary>
 /// <satisfies id="DF-REQ-001@v1" />
 /// <satisfies id="DF-REQ-002@v1" />
 public static RequirementAuditResult? Build(
  ResolvedBuild build,
  InputSnapshot snapshot,
  DiagnosticBag diagnostics,
  IReadOnlyList<ApiMember>? apiMembers = null,
  IReadOnlyList<DoxygenSymbol>? doxygenSymbols = null,
  IReadOnlyList<RustdocSymbol>? rustdocSymbols = null)
 {
  if (build.Config.Requirements is not { } options) return null;
  string relative = PathRules.Portable(options.Output);
  if (!relative.EndsWith(".md", StringComparison.Ordinal) || relative.StartsWith('_'))
   throw new DocForgeException("DOC_REQ_OUTPUT", "Requirements output must be a portable Markdown page path outside reserved routes.");
  _ = PathRules.Confined(build.SourceRoot, relative);

  var specs = new Dictionary<string, MutableReq>(StringComparer.Ordinal);
  var dependencies = new HashSet<string>(PathRules.Comparison == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

  foreach (string source in options.Sources.Order(StringComparer.Ordinal))
  {
   string fullPath = PathRules.Canonical(Path.GetFullPath(source, build.Directory));
   string relPath = PathRules.Portable(Path.GetRelativePath(build.Directory, fullPath));
   dependencies.Add(fullPath);
   string text = snapshot.ReadText(fullPath);
   var parsed = fullPath.EndsWith(".sdoc", StringComparison.OrdinalIgnoreCase)
    ? ParseStrictDoc(relPath, text)
    : fullPath.EndsWith(".rst", StringComparison.OrdinalIgnoreCase)
     ? ParseRst(relPath, text)
     : ParseMarkdown(relPath, text);
   foreach (var item in parsed)
   {
    if (!specs.TryAdd(item.Id, item))
     diagnostics.Add(new("DOC_REQ_DUPLICATE_ID", $"Duplicate requirement ID: {item.Id}", Source: new(item.SourceFile, item.SourceLine, 1)));
   }
  }

  string? sealFormat = null;
  int sealSignatures = 0;
  if (options.ReqForgeBundle is { Length: > 0 } bundlePath)
  {
   string fullBundle = PathRules.Canonical(Path.GetFullPath(bundlePath, build.Directory));
   string relBundle = PathRules.Portable(Path.GetRelativePath(build.Directory, fullBundle));
   dependencies.Add(fullBundle);
   MergeReqForgeBundle(relBundle, snapshot.ReadText(fullBundle), specs, diagnostics, out sealFormat, out sealSignatures);
  }

  // Merge C# XDoc, Doxygen, and Rustdoc traces as code anchors and detect orphan traces.
  var orphanTraces = new List<string>();
  if (apiMembers is not null)
  {
   foreach (var m in apiMembers)
   {
    foreach (var trace in ApiDocumentation.RequirementTraces(m.Xml))
    {
     if (specs.TryGetValue(trace.Id, out var req))
     {
      if (!req.Anchors.Any(a => a.Kind == trace.Kind && a.Symbol == m.Name && a.File == m.Source.Path))
       req.Anchors.Add(new(trace.Kind, m.Source.Path, m.Source.Line, m.Name, "csharp"));
     }
     else
     {
      orphanTraces.Add($"{trace.Id} <- {m.Name} ({m.Source.Path}:{m.Source.Line})");
      diagnostics.Add(new("DOC_REQ_ORPHAN_TRACE", $"API symbol '{m.Name}' references unknown requirement '{trace.Id}'.", options.FailOnOrphanTraces ? Severity.Error : Severity.Warning, m.Source));
     }
    }
   }
  }
  if (doxygenSymbols is not null)
  {
   foreach (var sym in doxygenSymbols)
   {
    foreach (var trace in sym.RequirementTraces)
    {
     if (specs.TryGetValue(trace.Id, out var req))
     {
      if (!req.Anchors.Any(a => a.Kind == trace.Kind && a.Symbol == sym.QualifiedName && a.File == sym.File))
       req.Anchors.Add(new(trace.Kind, sym.File, sym.Line, sym.QualifiedName, sym.Language, sym.Brief));
     }
     else
     {
      orphanTraces.Add($"{trace.Id} <- {sym.QualifiedName} ({sym.File}:{sym.Line})");
      diagnostics.Add(new("DOC_REQ_ORPHAN_TRACE", $"Doxygen symbol '{sym.QualifiedName}' references unknown requirement '{trace.Id}'.", options.FailOnOrphanTraces ? Severity.Error : Severity.Warning, new(sym.File, Math.Max(1, sym.Line), 1)));
     }
    }
   }
  }
  if (rustdocSymbols is not null)
  {
   foreach (var sym in rustdocSymbols)
   {
    foreach (var trace in sym.RequirementTraces)
    {
     if (specs.TryGetValue(trace.Id, out var req))
     {
      if (!req.Anchors.Any(a => a.Kind == trace.Kind && a.Symbol == sym.QualifiedName && a.File == sym.File))
       req.Anchors.Add(new(trace.Kind, sym.File, sym.Line, sym.QualifiedName, "rust", sym.Docs.Split('\n').FirstOrDefault()));
     }
     else
     {
      orphanTraces.Add($"{trace.Id} <- {sym.QualifiedName} ({sym.File}:{sym.Line})");
      diagnostics.Add(new("DOC_REQ_ORPHAN_TRACE", $"Rustdoc symbol '{sym.QualifiedName}' references unknown requirement '{trace.Id}'.", options.FailOnOrphanTraces ? Severity.Error : Severity.Warning, new(sym.File, Math.Max(1, sym.Line), 1)));
     }
    }
   }
  }

  // Compute parent/child links and validate hierarchy.
  var childrenByParent = new Dictionary<string, List<string>>(StringComparer.Ordinal);
  foreach (var req in specs.Values.OrderBy(r => r.Id, StringComparer.Ordinal))
  {
   if (req.Parent is { Length: > 0 } parent)
   {
    if (!specs.ContainsKey(parent))
     diagnostics.Add(new("DOC_REQ_UNRESOLVED_PARENT", $"Requirement '{req.Id}' references unknown parent '{parent}'.", Severity.Warning, new(req.SourceFile, req.SourceLine, 1)));
    else
    {
     if (!childrenByParent.TryGetValue(parent, out var list)) { list = []; childrenByParent[parent] = list; }
     list.Add(req.Id);
    }
   }
  }

  int minRank = TierRank(options.MinTier);
  bool policyPassed = true;
  var items = new List<RequirementAuditItem>();
  foreach (var req in specs.Values.OrderBy(r => r.Id, StringComparer.Ordinal))
  {
   string tier = NormalizeTier(req.Tier ?? InferStaticTier(req.Anchors));
   string normativeHash = req.NormativeSha256 ?? RenderCache.HashText($"{req.Id}|{req.Version}|{req.Title.Trim()}|{req.Statement.Trim()}|{req.Verification?.Trim()}");
   var children = childrenByParent.TryGetValue(req.Id, out var ch) ? ch.Order(StringComparer.Ordinal).ToArray() : [];
   var item = new RequirementAuditItem(
    req.Id,
    req.Version,
    req.Title,
    req.Statement.Trim(),
    req.Status,
    req.Parent,
    req.Tags.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
    req.Verification,
    req.SourceFile,
    req.SourceLine,
    normativeHash,
    tier,
    req.RequiredTier ?? options.MinTier,
    req.Staleness.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
    req.CoveragePercent,
    req.Anchors.OrderBy(a => a.Kind, StringComparer.Ordinal).ThenBy(a => a.File, StringComparer.Ordinal).ThenBy(a => a.Line).ToArray(),
    children);
   items.Add(item);

   if (minRank >= 0 && TierRank(tier) < minRank && tier != "WAIVED")
   {
    policyPassed = false;
    diagnostics.Add(new("DOC_REQ_POLICY_TIER", $"Requirement '{item.Id}' achieved {tier}, below required minimum {options.MinTier}.", Severity.Error, new(item.SourceFile, Math.Max(1, item.SourceLine), 1)));
   }
   if (item.Staleness.Count > 0)
   {
    if (options.FailOnStale) policyPassed = false;
    diagnostics.Add(new("DOC_REQ_STALE", $"Requirement '{item.Id}' has staleness markers: {string.Join(", ", item.Staleness)}.", options.FailOnStale ? Severity.Error : Severity.Warning, new(item.SourceFile, Math.Max(1, item.SourceLine), 1)));
   }
  }
  if (options.FailOnOrphanTraces && orphanTraces.Count > 0) policyPassed = false;

  var summary = new RequirementAuditSummary(
   Total: items.Count,
   T4Proven: items.Count(i => i.Tier == "T4_PROVEN"),
   T3Witnessed: items.Count(i => i.Tier == "T3_WITNESSED"),
   T2Executed: items.Count(i => i.Tier == "T2_EXECUTED"),
   T1Claimed: items.Count(i => i.Tier == "T1_CLAIMED"),
   T0Untraced: items.Count(i => i.Tier == "T0_UNTRACED"),
   Waived: items.Count(i => i.Tier == "WAIVED"),
   Stale: items.Count(i => i.Staleness.Count > 0),
   OrphanTraces: orphanTraces.Count,
   MinTier: options.MinTier,
   PolicyPassed: policyPassed,
   SealFormat: sealFormat,
   SealSignatures: sealSignatures);

  string md = RenderRegisterMarkdown(options, items, summary, orphanTraces);
  var page = MarkdownFrontend.Parse(relative, Path.Combine(build.SourceRoot, relative), md, diagnostics);
  page.Route = UrlPaths.RouteFor(relative);
  page.Dependencies.Clear();
  foreach (string dep in dependencies) page.Dependencies.Add(dep);
  foreach (var item in items)
  {
   string anchor = AnchorFor(item.Id);
   page.LocalSymbols.Add(new("req", "item", item.Id, anchor, $"{item.Id}: {item.Title}", new(item.SourceFile, Math.Max(1, item.SourceLine), 1)));
  }

  return new(page, items, items.ToDictionary(i => i.Id, StringComparer.Ordinal), summary, orphanTraces.Order(StringComparer.Ordinal).ToArray());
 }

 public static Task WriteAuditAsync(RequirementAuditResult? audit, string output, CancellationToken token)
 {
  if (audit is null) return Task.CompletedTask;
  string dir = Path.Combine(output, "_docforge");
  Directory.CreateDirectory(dir);
  var payload = new
  {
   schemaVersion = 1,
   engine = EngineVersion.Value,
   summary = audit.Summary,
   orphanTraces = audit.OrphanTraces,
   requirements = audit.Items
  };
  return File.WriteAllTextAsync(Path.Combine(dir, "requirements-audit.json"), JsonSerializer.Serialize(payload, ConfigurationJson.Options), token);
 }

 public static string AnchorFor(string id) => "req-" + MarkdownFrontend.Slug(id);

 public static string TierCssClass(string tier) => NormalizeTier(tier) switch
 {
  "T4_PROVEN" => "req-tier-t4",
  "T3_WITNESSED" => "req-tier-t3",
  "T2_EXECUTED" => "req-tier-t2",
  "T1_CLAIMED" => "req-tier-t1",
  "WAIVED" => "req-tier-waived",
  _ => "req-tier-t0"
 };

 public static string NormalizeTier(string? raw) => (raw ?? "").Trim().ToUpperInvariant() switch
 {
  "T4" or "T4_PROVEN" => "T4_PROVEN",
  "T3" or "T3_WITNESSED" => "T3_WITNESSED",
  "T2" or "T2_EXECUTED" => "T2_EXECUTED",
  "T1" or "T1_CLAIMED" => "T1_CLAIMED",
  "WAIVED" => "WAIVED",
  _ => "T0_UNTRACED"
 };

 private static int TierRank(string? raw) => (raw ?? "").Trim().ToUpperInvariant() switch
 {
  "" => -1,
  "T0" or "T0_UNTRACED" => 0,
  "T1" or "T1_CLAIMED" => 1,
  "T2" or "T2_EXECUTED" => 2,
  "T3" or "T3_WITNESSED" => 3,
  "T4" or "T4_PROVEN" => 4,
  _ => -1
 };

 private static string InferStaticTier(List<RequirementAnchor> anchors)
 {
  bool hasImpl = anchors.Any(a => a.Kind == "impl");
  bool hasVerifyOrFormal = anchors.Any(a => a.Kind is "verify" or "formal");
  return hasImpl && hasVerifyOrFormal ? "T1_CLAIMED" : "T0_UNTRACED";
 }

 private static string RenderRegisterMarkdown(RequirementsOptions options, IReadOnlyList<RequirementAuditItem> items, RequirementAuditSummary s, IReadOnlyList<string> orphanTraces)
 {
  var sb = new StringBuilder();
  sb.AppendLine($"# {options.Title}").AppendLine();
  string gate = s.PolicyPassed ? "PASS" : "FAIL";
  sb.AppendLine($"<div class=\"req-audit-strip\" data-policy=\"{gate.ToLowerInvariant()}\">");
  sb.AppendLine($"<span class=\"req-stat\"><strong>Total:</strong> {s.Total}</span>");
  sb.AppendLine($"<span class=\"req-tier req-tier-t4\">T4 Proven: {s.T4Proven}</span>");
  sb.AppendLine($"<span class=\"req-tier req-tier-t3\">T3 Witnessed: {s.T3Witnessed}</span>");
  sb.AppendLine($"<span class=\"req-tier req-tier-t2\">T2 Executed: {s.T2Executed}</span>");
  sb.AppendLine($"<span class=\"req-tier req-tier-t1\">T1 Claimed: {s.T1Claimed}</span>");
  sb.AppendLine($"<span class=\"req-tier req-tier-t0\">T0 Untraced: {s.T0Untraced}</span>");
  if (s.Waived > 0) sb.AppendLine($"<span class=\"req-tier req-tier-waived\">Waived: {s.Waived}</span>");
  if (s.Stale > 0) sb.AppendLine($"<span class=\"req-tier req-tier-stale\">Stale: {s.Stale}</span>");
  if (s.SealFormat is { Length: > 0 }) sb.AppendLine($"<span class=\"req-stat\"><strong>Attestation:</strong> {HtmlRenderer.Escape(s.SealFormat)} ({s.SealSignatures} sig)</span>");
  sb.AppendLine($"<span class=\"req-stat\"><strong>Audit Gate:</strong> {gate}</span>");
  sb.AppendLine("</div>").AppendLine();

  sb.AppendLine("## Traceability & Closure Matrix {#traceability-matrix}").AppendLine();
  sb.AppendLine("| ID | Version | Title | Closure Tier | Coverage | Anchors | Parent | Staleness |");
  sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- |");
  foreach (var item in items)
  {
   string anchor = AnchorFor(item.Id);
   string cov = item.CoveragePercent is { } c ? $"{c:0.#}%" : "—";
   string parentCell = item.Parent is { Length: > 0 } p ? $"[{EscapeCell(p)}](#{AnchorFor(p)})" : "—";
   string stale = item.Staleness.Count == 0 ? "None" : EscapeCell(string.Join(", ", item.Staleness));
   sb.AppendLine($"| [{EscapeCell(item.Id)}](#{anchor}) | `{EscapeCell(item.Version)}` | {EscapeCell(item.Title)} | <span class=\"req-tier {TierCssClass(item.Tier)}\">{item.Tier}</span> | {cov} | {item.Anchors.Count} | {parentCell} | {stale} |");
  }
  sb.AppendLine();

  if (orphanTraces.Count > 0)
  {
   sb.AppendLine("## Orphan Traceability Links {#orphan-traces}").AppendLine();
   foreach (string orphan in orphanTraces) sb.AppendLine($"- `{orphan}`");
   sb.AppendLine();
  }

  sb.AppendLine("## Normative Specifications {#normative-specifications}").AppendLine();
  foreach (var item in items)
  {
   string anchor = AnchorFor(item.Id);
   sb.AppendLine($"### {EscapeHeading(item.Id)} — {EscapeHeading(item.Title)} {{#{anchor}}}").AppendLine();
   sb.Append($"<div class=\"req-meta\"><span class=\"req-tier {TierCssClass(item.Tier)}\">{item.Tier}</span> ");
   sb.Append($"<code>{HtmlRenderer.Escape(item.Version)}</code> · ");
   sb.Append($"<span>Status: <strong>{HtmlRenderer.Escape(item.Status)}</strong></span> · ");
   sb.Append($"<span>Digest: <code>{item.NormativeSha256[..12]}</code></span>");
   if (item.CoveragePercent is { } cov) sb.Append($" · <span>AST Span Coverage: <strong>{cov:0.#}%</strong></span>");
   sb.AppendLine("</div>").AppendLine();

   if (item.Parent is { Length: > 0 } parent)
    sb.AppendLine($"- **Parent:** [{EscapeCell(parent)}](#{AnchorFor(parent)})");
   if (item.Children.Count > 0)
    sb.AppendLine("- **Children:** " + string.Join(", ", item.Children.Select(c => $"[{EscapeCell(c)}](#{AnchorFor(c)})")));
   if (item.Tags.Count > 0)
    sb.AppendLine("- **Tags:** " + string.Join(", ", item.Tags.Select(t => $"`{t}`")));
   sb.AppendLine($"- **Source:** `{item.SourceFile}:{item.SourceLine}`").AppendLine();

   if (!string.IsNullOrWhiteSpace(item.Statement))
    sb.AppendLine(item.Statement).AppendLine();
   if (!string.IsNullOrWhiteSpace(item.Verification))
    sb.AppendLine($"**Verification Criteria:** {item.Verification}").AppendLine();

   if (item.Anchors.Count > 0)
   {
    sb.AppendLine("| Kind | Language | Symbol | Location |");
    sb.AppendLine("| --- | --- | --- | --- |");
    foreach (var a in item.Anchors)
     sb.AppendLine($"| `{EscapeCell(a.Kind)}` | `{EscapeCell(a.Language)}` | `{EscapeCell(a.Symbol)}` | `{EscapeCell(a.File)}:{a.Line}` |");
    sb.AppendLine();
   }
  }

  if (options.GeneratePolyglotSymbols && items.Any(i => i.Anchors.Count > 0))
  {
   sb.AppendLine("## Verified Polyglot Symbol Index {#polyglot-symbols}").AppendLine();
   sb.AppendLine("| Symbol | Language | Role | Location | Requirements |");
   sb.AppendLine("| --- | --- | --- | --- | --- |");
   var grouped = items
    .SelectMany(i => i.Anchors.Select(a => (Anchor: a, ReqId: i.Id)))
    .GroupBy(x => (x.Anchor.Symbol, x.Anchor.Language, x.Anchor.Kind, x.Anchor.File, x.Anchor.Line))
    .OrderBy(g => g.Key.Language, StringComparer.Ordinal)
    .ThenBy(g => g.Key.Symbol, StringComparer.Ordinal);
   foreach (var g in grouped)
   {
    string reqLinks = string.Join(", ", g.Select(x => x.ReqId).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).Select(id => $"[{EscapeCell(id)}](#{AnchorFor(id)})"));
    sb.AppendLine($"| `{EscapeCell(g.Key.Symbol)}` | `{EscapeCell(g.Key.Language)}` | `{EscapeCell(g.Key.Kind)}` | `{EscapeCell(g.Key.File)}:{g.Key.Line}` | {reqLinks} |");
   }
   sb.AppendLine();
  }
  return sb.ToString();
 }

 private static List<MutableReq> ParseStrictDoc(string relPath, string text)
 {
  var results = new List<MutableReq>();
  string[] lines = text.Replace("\r\n", "\n").Split('\n');
  MutableReq? current = null;
  string? multilineField = null;
  var buffer = new StringBuilder();
  bool inRelations = false;
  string? relType = null;

  void Flush()
  {
   if (current is { Id.Length: > 0 }) results.Add(current);
   current = null; inRelations = false; relType = null;
  }

  for (int i = 0; i < lines.Length; i++)
  {
   string line = lines[i];
   if (multilineField is not null)
   {
    if (line.Trim() == "<<<")
    {
     AssignField(current!, multilineField, buffer.ToString().Trim());
     multilineField = null; buffer.Clear();
    }
    else buffer.AppendLine(line);
    continue;
   }
   string trimmed = line.Trim();
   if (trimmed == "[REQUIREMENT]")
   {
    Flush();
    current = new MutableReq { SourceFile = relPath, SourceLine = i + 1, Version = "v1", Status = "Proposed" };
    continue;
   }
   if (trimmed.StartsWith('[') && trimmed.EndsWith(']') && trimmed != "[REQUIREMENT]")
   {
    Flush();
    continue;
   }
   if (current is null) continue;
   if (trimmed == "RELATIONS:") { inRelations = true; relType = null; continue; }
   if (inRelations)
   {
    if (trimmed.StartsWith("- TYPE:", StringComparison.Ordinal)) relType = trimmed["- TYPE:".Length..].Trim();
    else if (trimmed.StartsWith("VALUE:", StringComparison.Ordinal) && string.Equals(relType, "Parent", StringComparison.OrdinalIgnoreCase))
     current.Parent = trimmed["VALUE:".Length..].Trim();
    else if (!trimmed.StartsWith('-') && !string.IsNullOrWhiteSpace(trimmed) && trimmed.Contains(':'))
     inRelations = false;
   }
   if (inRelations) continue;
   int colon = line.IndexOf(':');
   if (colon <= 0) continue;
   string key = line[..colon].Trim();
   string val = line[(colon + 1)..].Trim();
   if (val == ">>>") { multilineField = key; buffer.Clear(); }
   else AssignField(current, key, val);
  }
  Flush();
  return results;

  static void AssignField(MutableReq req, string key, string val)
  {
   switch (key)
   {
    case "UID": req.Id = val; break;
    case "TITLE": req.Title = val; break;
    case "STATUS": req.Status = val; break;
    case "VERSION": req.Version = val; break;
    case "STATEMENT": req.Statement = val; break;
    case "RATIONALE" or "COMMENT": req.Verification = string.IsNullOrWhiteSpace(req.Verification) ? val : req.Verification + " " + val; break;
    case "TAGS": req.Tags.AddRange(val.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)); break;
   }
  }
 }

 private static List<MutableReq> ParseMarkdown(string relPath, string text)
 {
  var results = new List<MutableReq>();
  string[] lines = text.Replace("\r\n", "\n").Split('\n');
  MutableReq? current = null;
  var body = new StringBuilder();

  void Flush()
  {
   if (current is not null)
   {
    current.Statement = body.ToString().Trim();
    results.Add(current);
   }
   current = null; body.Clear();
  }

  for (int i = 0; i < lines.Length; i++)
  {
   string line = lines[i];
   var m = MdHeader.Match(line);
   if (m.Success)
   {
    Flush();
    current = new MutableReq
    {
     Id = m.Groups["id"].Value,
     Version = m.Groups["ver"].Success ? m.Groups["ver"].Value : "v1",
     Title = m.Groups["title"].Value.Trim(),
     Status = "Active",
     SourceFile = relPath,
     SourceLine = i + 1
    };
    continue;
   }
   if (current is null) continue;
   if (line.StartsWith('#')) { Flush(); continue; }
   string trimmed = line.Trim();
   if (MdCommentMeta.Match(trimmed) is { Success: true } cm)
   {
    string k = cm.Groups["key"].Value.ToLowerInvariant();
    string v = cm.Groups["val"].Value.Trim();
    if (k == "parent") current.Parent = v;
    else if (k == "status") current.Status = v;
    else if (k == "tags") current.Tags.AddRange(v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    else if (k is "acceptance" or "verification") current.Verification = v;
    else if (k == "min_tier") current.RequiredTier = v;
    continue;
   }
   if (trimmed.StartsWith("- **Parent:**", StringComparison.OrdinalIgnoreCase))
    current.Parent = trimmed["- **Parent:**".Length..].Trim().Trim('`');
   else if (trimmed.StartsWith("- **Status:**", StringComparison.OrdinalIgnoreCase))
    current.Status = trimmed["- **Status:**".Length..].Trim().Trim('`');
   else if (trimmed.StartsWith("- **Tags:**", StringComparison.OrdinalIgnoreCase))
    current.Tags.AddRange(trimmed["- **Tags:**".Length..].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(t => t.Trim('`')));
   else if (trimmed.StartsWith("- **Verification:**", StringComparison.OrdinalIgnoreCase))
    current.Verification = trimmed["- **Verification:**".Length..].Trim();
   else if (trimmed.StartsWith("- **Acceptance:**", StringComparison.OrdinalIgnoreCase))
    current.Verification = trimmed["- **Acceptance:**".Length..].Trim();
   else if (!trimmed.StartsWith("- **", StringComparison.Ordinal))
    body.AppendLine(line);
  }
  Flush();
  return results;
 }

 private static List<MutableReq> ParseRst(string relPath, string text)
 {
  var results = new List<MutableReq>();
  string[] lines = text.Replace("\r\n", "\n").Split('\n');
  MutableReq? current = null;
  var body = new StringBuilder();

  void Flush()
  {
   if (current is { Id.Length: > 0 })
   {
    current.Statement = body.ToString().Trim();
    results.Add(current);
   }
   current = null; body.Clear();
  }

  for (int i = 0; i < lines.Length; i++)
  {
   string line = lines[i];
   var m = RstReq.Match(line);
   if (m.Success)
   {
    Flush();
    current = new MutableReq { Title = m.Groups["title"].Value.Trim(), Version = "v1", Status = "Active", SourceFile = relPath, SourceLine = i + 1 };
    continue;
   }
   if (current is null) continue;
   if (line.Length > 0 && !char.IsWhiteSpace(line[0])) { Flush(); continue; }
   string trimmed = line.Trim();
   if (trimmed.StartsWith(":id:", StringComparison.OrdinalIgnoreCase)) current.Id = trimmed[4..].Trim();
   else if (trimmed.StartsWith(":version:", StringComparison.OrdinalIgnoreCase)) current.Version = trimmed[9..].Trim();
   else if (trimmed.StartsWith(":status:", StringComparison.OrdinalIgnoreCase)) current.Status = trimmed[8..].Trim();
   else if (trimmed.StartsWith(":links:", StringComparison.OrdinalIgnoreCase)) current.Parent = trimmed[7..].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
   else if (trimmed.StartsWith(":tags:", StringComparison.OrdinalIgnoreCase)) current.Tags.AddRange(trimmed[6..].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
   else if (!trimmed.StartsWith(':')) body.AppendLine(trimmed);
  }
  Flush();
  return results;
 }

 private static void MergeReqForgeBundle(
  string relPath,
  string jsonText,
  Dictionary<string, MutableReq> specs,
  DiagnosticBag diagnostics,
  out string? sealFormat,
  out int sealSignatures)
 {
  sealFormat = null;
  sealSignatures = 0;
  try
  {
   using var doc = JsonDocument.Parse(jsonText);
   var root = doc.RootElement;

   // Transparently unwrap signed DSSE envelopes (reqforge seal --dsse)
   JsonElement reportRoot = root;
   JsonDocument? innerDoc = null;
   try
   {
    if (root.TryGetProperty("payloadType", out var pt) && root.TryGetProperty("payload", out var payloadEl))
    {
     sealFormat = pt.GetString() ?? "dsse";
     if (root.TryGetProperty("signatures", out var sigs) && sigs.ValueKind == JsonValueKind.Array)
      sealSignatures = sigs.GetArrayLength();
     byte[] decoded = Convert.FromBase64String(payloadEl.GetString() ?? "");
     innerDoc = JsonDocument.Parse(decoded);
     reportRoot = innerDoc.RootElement.TryGetProperty("predicate", out var pred) ? pred : innerDoc.RootElement;
    }
    else if (root.TryGetProperty("report", out var embedded))
    {
     sealFormat = "closure-bundle";
     reportRoot = embedded;
    }

    if (!reportRoot.TryGetProperty("requirements", out var reqsEl))
     return;

    IEnumerable<JsonElement> entries = reqsEl.ValueKind switch
    {
     JsonValueKind.Object => reqsEl.EnumerateObject().Select(p => p.Value),
     JsonValueKind.Array => reqsEl.EnumerateArray().ToArray(),
     _ => []
    };

    foreach (var el in entries)
    {
     string id = ReadStr(el, "id") ?? "";
     if (string.IsNullOrWhiteSpace(id)) continue;
     if (!specs.TryGetValue(id, out var req))
     {
      req = new MutableReq
      {
       Id = id,
       Title = ReadStr(el, "title") ?? id,
       Version = ReadStr(el, "version") ?? "v1",
       Statement = ReadStr(el, "statement") ?? "",
       Verification = ReadStr(el, "acceptance"),
       Parent = ReadStr(el, "parent"),
       Status = "Tracked",
       SourceFile = el.TryGetProperty("location", out var loc) ? ReadStr(loc, "file") ?? relPath : relPath,
       SourceLine = el.TryGetProperty("location", out var loc2) && loc2.TryGetProperty("line", out var ln) && ln.TryGetInt32(out int lineNum) ? lineNum : 1
      };
      specs[id] = req;
     }

     if (ReadStr(el, "tier") is { Length: > 0 } tier) req.Tier = tier;
     if (ReadStr(el, "required_tier") is { Length: > 0 } reqTier) req.RequiredTier = reqTier;
     if ((ReadStr(el, "normative_sha256") ?? ReadStr(el, "statement_sha256")) is { Length: > 0 } hash) req.NormativeSha256 = hash;
     if (ReadStr(el, "acceptance") is { Length: > 0 } acc && string.IsNullOrWhiteSpace(req.Verification)) req.Verification = acc;
     if (el.TryGetProperty("staleness", out var staleEl) && staleEl.ValueKind == JsonValueKind.Array)
     {
      foreach (var st in staleEl.EnumerateArray())
       if (st.ValueKind == JsonValueKind.String && st.GetString() is { Length: > 0 } sVal) req.Staleness.Add(sVal);
     }
     if (el.TryGetProperty("coverage", out var covEl) && covEl.ValueKind == JsonValueKind.Object)
     {
      if (covEl.TryGetProperty("percent", out var pct) && pct.TryGetDouble(out double p)) req.CoveragePercent = p;
      else if (covEl.TryGetProperty("covered_lines", out var cl) && covEl.TryGetProperty("total_lines", out var tl) && cl.TryGetDouble(out double c) && tl.TryGetDouble(out double t) && t > 0)
       req.CoveragePercent = Math.Round(100.0 * c / t, 1);
     }

     double totalCovHit = 0, totalCovExec = 0;
     void AddAnchorsFrom(JsonElement arr, string? defaultKind)
     {
      foreach (var a in arr.EnumerateArray())
      {
       string kind = defaultKind ?? ReadStr(a, "kind") ?? "impl";
       string file = ReadStr(a, "file") ?? "";
       int line = 1;
       if (a.TryGetProperty("line", out var al) && al.TryGetInt32(out int n)) line = n;
       else if (a.TryGetProperty("span", out var sp) && sp.ValueKind == JsonValueKind.Array && sp.GetArrayLength() > 0 && sp[0].TryGetInt32(out int sn)) line = sn;
       string symbol = ReadStr(a, "symbol") ?? "";
       string lang = ReadStr(a, "language") ?? InferLanguageFromPath(file);
       string? docSummary = ReadStr(a, "doc_summary");
       if (a.TryGetProperty("coverage", out var aCov) && aCov.ValueKind == JsonValueKind.Object)
       {
        if (aCov.TryGetProperty("lines_hit", out var lh) && aCov.TryGetProperty("lines_executable", out var le) && lh.TryGetDouble(out double h) && le.TryGetDouble(out double e) && e > 0)
        {
         totalCovHit += h;
         totalCovExec += e;
        }
       }
       if (!string.IsNullOrWhiteSpace(symbol) && !req.Anchors.Any(x => x.Kind == kind && x.Symbol == symbol && x.File == file))
        req.Anchors.Add(new(kind, file, Math.Max(1, line), symbol, lang, docSummary));
      }
     }

     if (el.TryGetProperty("anchors", out var anchorsEl) && anchorsEl.ValueKind == JsonValueKind.Array) AddAnchorsFrom(anchorsEl, null);
     if (el.TryGetProperty("impl_anchors", out var implEl) && implEl.ValueKind == JsonValueKind.Array) AddAnchorsFrom(implEl, "impl");
     if (el.TryGetProperty("verify_anchors", out var verEl) && verEl.ValueKind == JsonValueKind.Array) AddAnchorsFrom(verEl, "verify");
     if (el.TryGetProperty("formal_anchors", out var frmEl) && frmEl.ValueKind == JsonValueKind.Array) AddAnchorsFrom(frmEl, "formal");
     if (req.CoveragePercent is null && totalCovExec > 0)
      req.CoveragePercent = Math.Round(100.0 * totalCovHit / totalCovExec, 1);
    }
   }
   finally { innerDoc?.Dispose(); }
  }
  catch (Exception e) when (e is JsonException or FormatException)
  {
   diagnostics.Add(new("DOC_REQ_BUNDLE_INVALID", $"Invalid ReqForge bundle '{relPath}': {e.Message}", Source: new(relPath, 1, 1)));
  }
 }

 private static string InferLanguageFromPath(string path) => Path.GetExtension(path).ToLowerInvariant() switch
 {
  ".rs" => "rust",
  ".cs" => "csharp",
  ".cpp" or ".cc" or ".cxx" or ".hpp" or ".hh" => "cpp",
  ".c" or ".h" => "c",
  ".sv" or ".svh" or ".v" => "systemverilog",
  ".py" => "python",
  _ => "unknown"
 };

 private static string? ReadStr(JsonElement el, string name) =>
  el.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String ? prop.GetString() : null;

 private static string EscapeCell(string value) => value.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
 private static string EscapeHeading(string value) => value.Replace("\\", "\\\\").Replace("#", "\\#").Replace("{", "\\{").Replace("}", "\\}");

 private sealed class MutableReq
 {
  public string Id { get; set; } = "";
  public string Version { get; set; } = "v1";
  public string Title { get; set; } = "";
  public string Statement { get; set; } = "";
  public string Status { get; set; } = "Proposed";
  public string? Parent { get; set; }
  public List<string> Tags { get; } = [];
  public string? Verification { get; set; }
  public string SourceFile { get; set; } = "";
  public int SourceLine { get; set; } = 1;
  public string? NormativeSha256 { get; set; }
  public string? Tier { get; set; }
  public string? RequiredTier { get; set; }
  public List<string> Staleness { get; } = [];
  public double? CoveragePercent { get; set; }
  public List<RequirementAnchor> Anchors { get; } = [];
 }
}
