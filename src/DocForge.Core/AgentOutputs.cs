using System.Text;
using System.Text.Json;
namespace DocForge;

public sealed record AgentPageSummary(
 string Route,
 string RelativePath,
 string Title,
 int WordCount,
 int EstimatedTokens,
 IReadOnlyList<AgentHeadingSummary> Headings);

public sealed record AgentHeadingSummary(string Id, string Title, int Level);

public sealed record AgentSymbolSummary(string Domain, string Kind, string Name, string Title, string Url);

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
 int EstimatedAgentTokens,
 int ErrorCount,
 int WarningCount,
 RequirementAuditSummary? Requirements,
 IReadOnlyList<Diagnostic> Diagnostics);

public static class AgentOutputs
{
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
   int estTokens = (int)Math.Ceiling(words * 1.33);
   return new AgentPageSummary(
    p.Route,
    p.RelativePath,
    p.Title,
    words,
    estTokens,
    p.Headings.Select(h => new AgentHeadingSummary(h.Id, h.Title, h.Level)).ToArray());
  }).ToArray();

  var symbols = pages
   .SelectMany(p => p.LocalSymbols.Select(s => new AgentSymbolSummary(s.Domain, s.Kind, s.Name, s.Title, UrlPaths.Site(build.Config.BasePath, p.Route, s.Anchor))))
   .OrderBy(s => s.Domain, StringComparer.Ordinal)
   .ThenBy(s => s.Kind, StringComparer.Ordinal)
   .ThenBy(s => s.Name, StringComparer.Ordinal)
   .ToArray();

  int totalTokens = pageSummaries.Sum(p => p.EstimatedTokens);

  string llmsTxt = RenderLlmsTxt(build, options, pageSummaries, symbols, requirements, totalTokens);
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
   pages = pageSummaries,
   symbols,
   requirementsAudit = requirements?.Summary
  };

  await File.WriteAllTextAsync(Path.Combine(dir, "llms.txt"), llmsTxt, token);
  await File.WriteAllTextAsync(Path.Combine(dir, "llms-full.txt"), llmsFull, token);
  await File.WriteAllTextAsync(Path.Combine(dir, "agent-index.json"), JsonSerializer.Serialize(agentIndex, ConfigurationJson.Options), token);

  if (options.RootLlmsTxt)
  {
   await File.WriteAllTextAsync(Path.Combine(output, "llms.txt"), llmsTxt, token);
   await File.WriteAllTextAsync(Path.Combine(output, "llms-full.txt"), llmsFull, token);
  }
 }

 public static DocForgeAuditReport CreateAuditReport(
  ResolvedBuild build,
  IReadOnlyList<DocPage> pages,
  RequirementAuditResult? requirements,
  BuildResult buildResult)
 {
  var apiMembers = pages.SelectMany(p => p.ApiMembers).ToArray();
  int documented = apiMembers.Count(m => !string.IsNullOrWhiteSpace(m.Xml));
  double apiCov = apiMembers.Length == 0 ? 100.0 : Math.Round(100.0 * documented / apiMembers.Length, 1);
  int symbols = pages.Sum(p => p.LocalSymbols.Count);
  int estTokens = pages.Where(p => !p.ExcludeFromSearch).Sum(p => (int)Math.Ceiling(CountWords(p.Text) * 1.33));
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
   EstimatedAgentTokens: estTokens,
   ErrorCount: errors,
   WarningCount: warnings,
   Requirements: requirements?.Summary,
   Diagnostics: buildResult.Diagnostics.OrderBy(d => d.Source?.Path ?? "", StringComparer.Ordinal).ThenBy(d => d.Source?.Line ?? 0).ThenBy(d => d.Code, StringComparer.Ordinal).ThenBy(d => d.Message, StringComparer.Ordinal).ToArray());
 }

 private static string RenderLlmsTxt(
  ResolvedBuild build,
  AgentDocsOptions options,
  IReadOnlyList<AgentPageSummary> pages,
  IReadOnlyList<AgentSymbolSummary> symbols,
  RequirementAuditResult? requirements,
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
  sb.AppendLine($"- Version: `{build.Config.Version}` | Locale: `{build.Config.Locale}` | Pages: `{pages.Count}` | Symbols: `{symbols.Count}` | Est. Tokens: `{totalTokens}`");
  if (requirements is { Summary: var s })
  {
   sb.AppendLine($"- Requirements Audit: `{s.Total}` total (`T4={s.T4Proven}`, `T3={s.T3Witnessed}`, `T2={s.T2Executed}`, `T1={s.T1Claimed}`, `T0={s.T0Untraced}`, `Waived={s.Waived}`, `Stale={s.Stale}`, Gate=`{(s.PolicyPassed ? "PASS" : "FAIL")}`)");
  }
  sb.AppendLine();

  sb.AppendLine("## Documentation Pages");
  sb.AppendLine();
  foreach (var p in pages)
  {
   string url = UrlPaths.Site(build.Config.BasePath, p.Route);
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

 private static int CountWords(string text)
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
