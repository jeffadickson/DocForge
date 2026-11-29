using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace DocForge;

public sealed record AgentPageSummary(
 string Route,
 string RelativePath,
 string Title,
 int WordCount,
 int EstimatedTokens,
 string? MarkdownUrl,
 IReadOnlyList<AgentHeadingSummary> Headings);

public sealed record AgentHeadingSummary(string Id, string Title, int Level);

public sealed record AgentSymbolSummary(string Domain, string Kind, string Name, string Title, string Url);

public sealed record AgentChunk(
 string Id,
 string Kind,
 string Title,
 string Breadcrumb,
 string Route,
 string Anchor,
 string Url,
 string? MarkdownUrl,
 string SourcePath,
 int StartLine,
 int EstimatedTokens,
 string Sha256,
 IReadOnlyList<string> Symbols,
 IReadOnlyList<string> RequirementIds,
 string Text);

public sealed record GraphNode(
 string Id,
 string Kind,
 string Label,
 string? Language = null,
 string? Tier = null,
 string? Url = null,
 string? Source = null,
 string? Digest = null);

public sealed record GraphEdge(string From, string Relation, string To);

public sealed record DocForgeAuditReport(
 int SchemaVersion,
 string Project,
 string Version,
 string Locale,
 bool Passed,
 int Pages,
 int ApiMembers,
 int DocumentedApiMembers,
 double ApiDocCoveragePercent,
 int Symbols,
 int Chunks,
 int GraphNodes,
 int GraphEdges,
 int EstimatedAgentTokens,
 int ErrorCount,
 int WarningCount,
 RequirementAuditSummary? Requirements,
 IReadOnlyList<Diagnostic> Diagnostics);

public static class AgentOutputs
{
 private static readonly Regex ReqIdRef = new(@"\b([A-Z]{2,8}-[A-Z0-9]{1,8}(?:-[0-9]{1,5})?)\b", RegexOptions.Compiled);

 public static string MarkdownMirrorRelativePath(string route)
 {
  string clean = route.TrimStart('/');
  string withoutHtml = clean.EndsWith(".html", StringComparison.OrdinalIgnoreCase) ? clean[..^5] : clean;
  return "_docforge/md/" + withoutHtml + ".md";
 }

 /// <summary>Emits deterministic agent-ready documentation artifacts: llms.txt, llms-full.txt, per-page Markdown mirrors, RAG chunks, and knowledge graph.</summary>
 /// <satisfies id="DF-AGT-001@v1" />
 public static async Task WriteAsync(
  ResolvedBuild build,
  IReadOnlyList<DocPage> pages,
  RequirementAuditResult? requirements,
  string output,
  CancellationToken token)
 {
  var options = build.Config.AgentDocs ?? new AgentDocsOptions();
  if (!options.Enabled) return;

  string dir = Path.Combine(output, "_docforge");
  Directory.CreateDirectory(dir);

  var visiblePages = pages.Where(p => !p.ExcludeFromSearch).OrderBy(p => p.Route, StringComparer.Ordinal).ToArray();
  var pageSummaries = visiblePages.Select(p =>
  {
   int words = CountWords(p.Text);
   int estTokens = EstimateTokens(words);
   string? mdUrl = options.MarkdownMirrors ? UrlPaths.Site(build.Config.BasePath, MarkdownMirrorRelativePath(p.Route)) : null;
   return new AgentPageSummary(
    p.Route,
    p.RelativePath,
    p.Title,
    words,
    estTokens,
    mdUrl,
    p.Headings.Select(h => new AgentHeadingSummary(h.Id, h.Title, h.Level)).ToArray());
  }).ToArray();

  var symbols = pages
   .SelectMany(p => p.LocalSymbols.Select(s => new AgentSymbolSummary(s.Domain, s.Kind, s.Name, s.Title, UrlPaths.Site(build.Config.BasePath, p.Route, s.Anchor))))
   .OrderBy(s => s.Domain, StringComparer.Ordinal)
   .ThenBy(s => s.Kind, StringComparer.Ordinal)
   .ThenBy(s => s.Name, StringComparer.Ordinal)
   .ToArray();

  var chunks = BuildChunks(build, options, visiblePages, requirements);
  var (nodes, edges) = BuildKnowledgeGraph(build, visiblePages, requirements);
  int totalTokens = pageSummaries.Sum(p => p.EstimatedTokens);

  string llmsTxt = RenderLlmsTxt(build, options, pageSummaries, symbols, requirements, chunks.Count, nodes.Count, edges.Count, totalTokens);
  string llmsFull = RenderLlmsFull(build, options, visiblePages);
  var agentIndex = new
  {
   schemaVersion = 1,
   engine = EngineVersion.Value,
   project = build.Config.Project,
   version = build.Config.Version,
   locale = build.Config.Locale,
   summary = options.Summary,
   estimatedTokens = totalTokens,
   chunkCount = chunks.Count,
   graphNodes = nodes.Count,
   graphEdges = edges.Count,
   pages = pageSummaries,
   symbols,
   requirementsAudit = requirements?.Summary
  };

  await File.WriteAllTextAsync(Path.Combine(dir, "llms.txt"), llmsTxt, token);
  await File.WriteAllTextAsync(Path.Combine(dir, "llms-full.txt"), llmsFull, token);
  await File.WriteAllTextAsync(Path.Combine(dir, "agent-index.json"), JsonSerializer.Serialize(agentIndex, ConfigurationJson.Options), token);

  var ndjsonOpts = new JsonSerializerOptions(ConfigurationJson.Options) { WriteIndented = false };
  var chunkLines = new StringBuilder();
  foreach (var chunk in chunks) chunkLines.AppendLine(JsonSerializer.Serialize(chunk, ndjsonOpts));
  await File.WriteAllTextAsync(Path.Combine(dir, "agent-chunks.jsonl"), chunkLines.ToString(), token);

  var graphPayload = new
  {
   schemaVersion = 1,
   engine = EngineVersion.Value,
   project = build.Config.Project,
   version = build.Config.Version,
   nodes,
   edges
  };
  await File.WriteAllTextAsync(Path.Combine(dir, "knowledge-graph.json"), JsonSerializer.Serialize(graphPayload, ConfigurationJson.Options), token);

  if (options.MarkdownMirrors)
  {
   foreach (var p in visiblePages)
   {
    string relMirror = MarkdownMirrorRelativePath(p.Route);
    string target = PathRules.Confined(output, relMirror);
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    string mirrorBody = RenderPageMirror(build, p);
    await File.WriteAllTextAsync(target, mirrorBody, token);
   }
  }

  if (options.RootLlmsTxt)
  {
   await File.WriteAllTextAsync(Path.Combine(output, "llms.txt"), llmsTxt, token);
   await File.WriteAllTextAsync(Path.Combine(output, "llms-full.txt"), llmsFull, token);
  }
 }

 /// <summary>Computes a deterministic build, API documentation coverage, requirements closure, and agent corpus audit report.</summary>
 /// <satisfies id="DF-AGT-003@v1" />
 public static DocForgeAuditReport CreateAuditReport(
  ResolvedBuild build,
  IReadOnlyList<DocPage> pages,
  RequirementAuditResult? requirements,
  BuildResult buildResult)
 {
  var options = build.Config.AgentDocs ?? new AgentDocsOptions();
  var visiblePages = pages.Where(p => !p.ExcludeFromSearch).OrderBy(p => p.Route, StringComparer.Ordinal).ToArray();
  var apiMembers = pages.SelectMany(p => p.ApiMembers).ToArray();
  int documented = apiMembers.Count(m => !string.IsNullOrWhiteSpace(m.Xml));
  double apiCov = apiMembers.Length == 0 ? 100.0 : Math.Round(100.0 * documented / apiMembers.Length, 1);
  int symbols = pages.Sum(p => p.LocalSymbols.Count);
  int estTokens = visiblePages.Sum(p => EstimateTokens(CountWords(p.Text)));
  var chunks = options.Enabled ? BuildChunks(build, options, visiblePages, requirements) : [];
  var (nodes, edges) = options.Enabled ? BuildKnowledgeGraph(build, visiblePages, requirements) : ([], []);
  int errors = buildResult.Diagnostics.Count(d => d.Severity == Severity.Error);
  int warnings = buildResult.Diagnostics.Count(d => d.Severity == Severity.Warning);
  bool passed = buildResult.Success && (requirements is null || requirements.Summary.PolicyPassed);
  return new(
   SchemaVersion: 1,
   Project: build.Config.Project,
   Version: build.Config.Version,
   Locale: build.Config.Locale,
   Passed: passed,
   Pages: pages.Count,
   ApiMembers: apiMembers.Length,
   DocumentedApiMembers: documented,
   ApiDocCoveragePercent: apiCov,
   Symbols: symbols,
   Chunks: chunks.Count,
   GraphNodes: nodes.Count,
   GraphEdges: edges.Count,
   EstimatedAgentTokens: estTokens,
   ErrorCount: errors,
   WarningCount: warnings,
   Requirements: requirements?.Summary,
   Diagnostics: buildResult.Diagnostics.OrderBy(d => d.Source?.Path ?? "", StringComparer.Ordinal).ThenBy(d => d.Source?.Line ?? 0).ThenBy(d => d.Code, StringComparer.Ordinal).ThenBy(d => d.Message, StringComparer.Ordinal).ToArray());
 }

 private static List<AgentChunk> BuildChunks(
  ResolvedBuild build,
  AgentDocsOptions options,
  IReadOnlyList<DocPage> visiblePages,
  RequirementAuditResult? requirements)
 {
  var knownReqs = requirements?.ById.Keys.ToHashSet(StringComparer.Ordinal) ?? new HashSet<string>(StringComparer.Ordinal);
  var chunks = new List<AgentChunk>();

  foreach (var page in visiblePages)
  {
   string? mdUrl = options.MarkdownMirrors ? UrlPaths.Site(build.Config.BasePath, MarkdownMirrorRelativePath(page.Route)) : null;
   var symbolsByAnchor = page.LocalSymbols.GroupBy(s => s.Anchor, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Select(x => $"{x.Domain}:{x.Kind}:{x.Name}").Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(), StringComparer.Ordinal);
   string[] lines = page.Text.Replace("\r\n", "\n").Split('\n');
   var headings = page.Headings.OrderBy(h => h.Source.Line).ToArray();

   if (headings.Length == 0)
   {
    string body = page.Text.Trim();
    chunks.Add(MakeChunk(build, page, "section", page.Title, page.Title, "", mdUrl, 1, body, [], knownReqs));
    continue;
   }

   for (int i = 0; i < headings.Length; i++)
   {
    var h = headings[i];
    int startIdx = Math.Clamp(h.Source.Line - 1, 0, Math.Max(0, lines.Length - 1));
    int endIdx = i + 1 < headings.Length ? Math.Clamp(headings[i + 1].Source.Line - 1, startIdx, lines.Length) : lines.Length;
    string sectionText = string.Join('\n', lines[startIdx..endIdx]).Trim();
    if (string.IsNullOrWhiteSpace(sectionText)) continue;

    string[] sectionSymbols = symbolsByAnchor.TryGetValue(h.Id, out var syms) ? syms : [];
    string kind = sectionSymbols.Any(s => s.StartsWith("req:item:", StringComparison.Ordinal))
     ? "requirement"
     : sectionSymbols.Any(s => s.StartsWith("dotnet:", StringComparison.Ordinal) || s.StartsWith("cpp:", StringComparison.Ordinal) || s.StartsWith("rust:", StringComparison.Ordinal))
      ? "api"
      : "section";
    string breadcrumb = h.Level <= 1 ? page.Title : $"{page.Title} > {h.Title}";
    chunks.Add(MakeChunk(build, page, kind, h.Title, breadcrumb, h.Id, mdUrl, h.Source.Line, sectionText, sectionSymbols, knownReqs));
   }
  }

  return chunks.OrderBy(c => c.Route, StringComparer.Ordinal).ThenBy(c => c.StartLine).ThenBy(c => c.Id, StringComparer.Ordinal).ToList();
 }

 private static AgentChunk MakeChunk(
  ResolvedBuild build,
  DocPage page,
  string kind,
  string title,
  string breadcrumb,
  string anchor,
  string? mdUrl,
  int startLine,
  string text,
  IReadOnlyList<string> symbols,
  HashSet<string> knownReqs)
 {
  string url = string.IsNullOrEmpty(anchor) ? UrlPaths.Site(build.Config.BasePath, page.Route) : UrlPaths.Site(build.Config.BasePath, page.Route, anchor);
  var reqIds = new HashSet<string>(StringComparer.Ordinal);
  foreach (string sym in symbols)
  {
   if (sym.StartsWith("req:item:", StringComparison.Ordinal)) reqIds.Add(sym["req:item:".Length..]);
  }
  foreach (Match m in ReqIdRef.Matches(text))
  {
   string candidate = m.Groups[1].Value;
   if (knownReqs.Count == 0 || knownReqs.Contains(candidate)) reqIds.Add(candidate);
  }
  string sha = RenderCache.HashText($"{page.Route}|{anchor}|{text}");
  string id = "chk-" + sha[..16];
  return new(
   Id: id,
   Kind: kind,
   Title: title,
   Breadcrumb: breadcrumb,
   Route: page.Route,
   Anchor: anchor,
   Url: url,
   MarkdownUrl: mdUrl,
   SourcePath: page.RelativePath,
   StartLine: Math.Max(1, startLine),
   EstimatedTokens: EstimateTokens(CountWords(text)),
   Sha256: sha,
   Symbols: symbols,
   RequirementIds: reqIds.Order(StringComparer.Ordinal).ToArray(),
   Text: text);
 }

 private static (IReadOnlyList<GraphNode> Nodes, IReadOnlyList<GraphEdge> Edges) BuildKnowledgeGraph(
  ResolvedBuild build,
  IReadOnlyList<DocPage> visiblePages,
  RequirementAuditResult? requirements)
 {
  var nodes = new Dictionary<string, GraphNode>(StringComparer.Ordinal);
  var edges = new HashSet<GraphEdge>();

  foreach (var page in visiblePages)
  {
   string pageId = "page:" + page.Route;
   nodes[pageId] = new(pageId, "page", page.Title, Url: UrlPaths.Site(build.Config.BasePath, page.Route), Source: page.RelativePath);

   foreach (var sym in page.LocalSymbols)
   {
    if (sym.Domain == "req" && sym.Kind == "item") continue;
    string symId = $"sym:{sym.Domain}:{sym.Kind}:{sym.Name}";
    nodes.TryAdd(symId, new(symId, "symbol", sym.Name, Language: sym.Domain, Url: UrlPaths.Site(build.Config.BasePath, page.Route, sym.Anchor), Source: $"{sym.Source.Path}:{sym.Source.Line}"));
    edges.Add(new(symId, "defined_on", pageId));
   }

   foreach (var link in page.Links)
   {
    string? targetUrl = link.Node.Url;
    if (string.IsNullOrWhiteSpace(targetUrl) || targetUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || targetUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) continue;
    string targetRoute = targetUrl.Split('#')[0].TrimStart('/');
    if (visiblePages.Any(p => string.Equals(p.Route, targetRoute, StringComparison.Ordinal)) && targetRoute != page.Route)
     edges.Add(new(pageId, "links_to", "page:" + targetRoute));
   }
  }

  if (requirements is not null)
  {
   foreach (var r in requirements.Items)
   {
    string reqNodeId = "req:" + r.Id;
    string reqUrl = UrlPaths.Site(build.Config.BasePath, requirements.Page.Route, RequirementEngine.AnchorFor(r.Id));
    nodes[reqNodeId] = new(reqNodeId, "requirement", $"{r.Id}: {r.Title}", Tier: r.Tier, Url: reqUrl, Source: $"{r.SourceFile}:{r.SourceLine}", Digest: r.NormativeSha256);
    edges.Add(new(reqNodeId, "defined_on", "page:" + requirements.Page.Route));
    if (r.Parent is { Length: > 0 } parent)
     edges.Add(new("req:" + parent, "parent_of", reqNodeId));

    foreach (var anchor in r.Anchors)
    {
     string symNodeId = $"sym:{anchor.Language}:{anchor.Symbol}";
     nodes.TryAdd(symNodeId, new(symNodeId, "symbol", anchor.Symbol, Language: anchor.Language, Source: $"{anchor.File}:{anchor.Line}"));
     string rel = anchor.Kind switch
     {
      "impl" => "implements",
      "verify" => "verifies",
      "formal" => "proves",
      _ => "refines"
     };
     edges.Add(new(symNodeId, rel, reqNodeId));
    }
   }
  }

  return (
   nodes.Values.OrderBy(n => n.Id, StringComparer.Ordinal).ToArray(),
   edges.OrderBy(e => e.From, StringComparer.Ordinal).ThenBy(e => e.Relation, StringComparer.Ordinal).ThenBy(e => e.To, StringComparer.Ordinal).ToArray());
 }

 private static string RenderPageMirror(ResolvedBuild build, DocPage page)
 {
  int tokens = EstimateTokens(CountWords(page.Text));
  var sb = new StringBuilder();
  sb.AppendLine("---");
  sb.AppendLine($"project: {build.Config.Project}");
  sb.AppendLine($"version: {build.Config.Version}");
  sb.AppendLine($"title: {page.Title}");
  sb.AppendLine($"route: {UrlPaths.Site(build.Config.BasePath, page.Route)}");
  sb.AppendLine($"source: {page.RelativePath}");
  sb.AppendLine($"estimated_tokens: {tokens}");
  sb.AppendLine($"sha256: {RenderCache.HashText(page.Text)}");
  sb.AppendLine("---");
  sb.AppendLine();
  sb.AppendLine(page.Text.Trim());
  return sb.ToString();
 }

 private static string RenderLlmsTxt(
  ResolvedBuild build,
  AgentDocsOptions options,
  IReadOnlyList<AgentPageSummary> pages,
  IReadOnlyList<AgentSymbolSummary> symbols,
  RequirementAuditResult? requirements,
  int chunkCount,
  int graphNodes,
  int graphEdges,
  int totalTokens)
 {
  var sb = new StringBuilder();
  sb.AppendLine($"# {build.Config.Project}");
  sb.AppendLine();
  if (!string.IsNullOrWhiteSpace(options.Summary))
  {
   sb.AppendLine($"> {options.Summary.Trim()}");
   sb.AppendLine();
  }
  sb.AppendLine($"- Version: `{build.Config.Version}` | Locale: `{build.Config.Locale}` | Pages: `{pages.Count}` | Symbols: `{symbols.Count}` | Chunks: `{chunkCount}` | Graph: `{graphNodes} nodes / {graphEdges} edges` | Est. Tokens: `{totalTokens}`");
  if (requirements is { Summary: var s })
  {
   sb.AppendLine($"- Requirements Audit: `{s.Total}` total (`T4={s.T4Proven}`, `T3={s.T3Witnessed}`, `T2={s.T2Executed}`, `T1={s.T1Claimed}`, `T0={s.T0Untraced}`, `Waived={s.Waived}`, `Stale={s.Stale}`, Gate=`{(s.PolicyPassed ? "PASS" : "FAIL")}`)");
  }
  sb.AppendLine();

  sb.AppendLine("## Documentation Pages");
  sb.AppendLine();
  foreach (var p in pages)
  {
   string url = p.MarkdownUrl ?? UrlPaths.Site(build.Config.BasePath, p.Route);
   string sections = p.Headings.Count > 1
    ? " — sections: " + string.Join(", ", p.Headings.Skip(1).Take(6).Select(h => h.Title))
    : "";
   sb.AppendLine($"- [{p.Title}]({url}) (`{p.RelativePath}`, ~{p.EstimatedTokens} tokens){sections}");
  }
  sb.AppendLine();

  if (requirements is { Items.Count: > 0 })
  {
   sb.AppendLine("## Normative Requirements");
   sb.AppendLine();
   foreach (var r in requirements.Items)
   {
    string url = UrlPaths.Site(build.Config.BasePath, requirements.Page.Route, RequirementEngine.AnchorFor(r.Id));
    sb.AppendLine($"- [{r.Id}@{r.Version}: {r.Title}]({url}) — `{r.Tier}` (anchors: {r.Anchors.Count})");
   }
   sb.AppendLine();
  }

  sb.AppendLine("## Machine-Readable Endpoints");
  sb.AppendLine();
  sb.AppendLine($"- [Full Corpus Markdown]({UrlPaths.Site(build.Config.BasePath, "_docforge/llms-full.txt")})");
  sb.AppendLine($"- [Heading-Aware RAG Chunks NDJSON]({UrlPaths.Site(build.Config.BasePath, "_docforge/agent-chunks.jsonl")})");
  sb.AppendLine($"- [Cross-Language Knowledge Graph JSON]({UrlPaths.Site(build.Config.BasePath, "_docforge/knowledge-graph.json")})");
  sb.AppendLine($"- [Structured Agent Index JSON]({UrlPaths.Site(build.Config.BasePath, "_docforge/agent-index.json")})");
  sb.AppendLine($"- [API Metadata JSON]({UrlPaths.Site(build.Config.BasePath, "_docforge/api.json")})");
  sb.AppendLine($"- [Symbol Index JSON]({UrlPaths.Site(build.Config.BasePath, "_docforge/symbols.json")})");
  if (requirements is not null)
   sb.AppendLine($"- [Requirements Audit JSON]({UrlPaths.Site(build.Config.BasePath, "_docforge/requirements-audit.json")})");
  sb.AppendLine($"- [Intersphinx Inventory]({UrlPaths.Site(build.Config.BasePath, "objects.inv")})");
  return sb.ToString();
 }

 private static string RenderLlmsFull(ResolvedBuild build, AgentDocsOptions options, IReadOnlyList<DocPage> pages)
 {
  var sb = new StringBuilder();
  sb.AppendLine($"# {build.Config.Project} — Complete Documentation Corpus ({build.Config.Version})");
  sb.AppendLine();
  int budget = options.MaxFullTextBytes;
  foreach (var p in pages)
  {
   string section = $"---\n## PAGE: {p.Title}\nSource: `{p.RelativePath}` | Route: `{UrlPaths.Site(build.Config.BasePath, p.Route)}`\n\n{p.Text.Trim()}\n\n";
   if (Encoding.UTF8.GetByteCount(sb.ToString()) + Encoding.UTF8.GetByteCount(section) > budget)
   {
    sb.AppendLine("<!-- Truncated at agentDocs.maxFullTextBytes budget -->");
    break;
   }
   sb.Append(section);
  }
  return sb.ToString();
 }

 public static int EstimateTokens(int wordCount) => (int)Math.Ceiling(wordCount * 1.33);

 public static int CountWords(string text)
 {
  int count = 0;
  bool inWord = false;
  foreach (char c in text)
  {
   if (char.IsLetterOrDigit(c))
   {
    if (!inWord) { count++; inWord = true; }
   }
   else inWord = false;
  }
  return count;
 }
}
