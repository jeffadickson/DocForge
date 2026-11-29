using System.Text.Json;
namespace DocForge;

public sealed record QueryMatch(
 int Score,
 AgentChunk Chunk);

public sealed record AgentQueryResponse(
 int SchemaVersion,
 string Project,
 string? Term,
 string? RequirementId,
 string? Symbol,
 int MaxTokens,
 int UsedTokens,
 int TotalMatches,
 bool Truncated,
 IReadOnlyList<QueryMatch> Matches,
 IReadOnlyList<GraphNode> RelatedNodes,
 IReadOnlyList<GraphEdge> RelatedEdges);

public static class AgentQuery
{
 /// <summary>Executes zero-server, token-budgeted context retrieval and knowledge-graph neighbor lookup against published DocForge shards.</summary>
 /// <satisfies id="DF-AGT-002@v1" />
 public static AgentQueryResponse Execute(
  ResolvedBuild build,
  string? term,
  string? requirementId,
  string? symbol,
  int maxTokens = 4000)
 {
  if (string.IsNullOrWhiteSpace(term) && string.IsNullOrWhiteSpace(requirementId) && string.IsNullOrWhiteSpace(symbol))
   throw new DocForgeException("DOC_QUERY_ARGUMENT", "query requires at least one of --term, --req, or --symbol.");
  if (maxTokens < 64)
   throw new DocForgeException("DOC_QUERY_BUDGET", "--max-tokens must be at least 64.");

  string chunksPath = Path.Combine(build.OutputRoot, "_docforge", "agent-chunks.jsonl");
  if (!File.Exists(chunksPath))
   throw new DocForgeException("DOC_QUERY_INDEX_MISSING", $"Agent chunk index not found at {chunksPath}. Run 'docforge build' or 'docforge audit' first.");

  var chunks = new List<AgentChunk>();
  foreach (string line in File.ReadLines(chunksPath))
  {
   if (string.IsNullOrWhiteSpace(line)) continue;
   if (JsonSerializer.Deserialize<AgentChunk>(line, ConfigurationJson.Options) is { } chunk)
    chunks.Add(chunk);
  }

  string[] terms = string.IsNullOrWhiteSpace(term)
   ? []
   : term.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

  var scored = new List<QueryMatch>();
  foreach (var chunk in chunks)
  {
   int score = ScoreChunk(chunk, terms, requirementId?.Trim(), symbol?.Trim());
   if (score > 0) scored.Add(new(score, chunk));
  }

  var ordered = scored
   .OrderByDescending(m => m.Score)
   .ThenBy(m => m.Chunk.Route, StringComparer.Ordinal)
   .ThenBy(m => m.Chunk.StartLine)
   .ThenBy(m => m.Chunk.Id, StringComparer.Ordinal)
   .ToArray();

  var selected = new List<QueryMatch>();
  int usedTokens = 0;
  bool truncated = false;
  foreach (var match in ordered)
  {
   int cost = Math.Max(1, match.Chunk.EstimatedTokens);
   if (selected.Count > 0 && usedTokens + cost > maxTokens)
   {
    truncated = true;
    continue;
   }
   selected.Add(match);
   usedTokens += cost;
  }

  var (relatedNodes, relatedEdges) = LoadGraphNeighbors(build, selected, requirementId?.Trim(), symbol?.Trim());
  return new(
   SchemaVersion: 1,
   Project: build.Config.Project,
   Term: term,
   RequirementId: requirementId,
   Symbol: symbol,
   MaxTokens: maxTokens,
   UsedTokens: usedTokens,
   TotalMatches: ordered.Length,
   Truncated: truncated,
   Matches: selected,
   RelatedNodes: relatedNodes,
   RelatedEdges: relatedEdges);
 }

 private static int ScoreChunk(AgentChunk chunk, string[] terms, string? reqId, string? symbol)
 {
  int score = 0;
  if (!string.IsNullOrEmpty(reqId))
  {
   if (chunk.RequirementIds.Any(r => r.Equals(reqId, StringComparison.OrdinalIgnoreCase)))
    score += chunk.Kind == "requirement" ? 120 : 60;
   else if (chunk.Text.Contains(reqId, StringComparison.OrdinalIgnoreCase))
    score += 20;
   else
    return 0;
  }

  if (!string.IsNullOrEmpty(symbol))
  {
   if (chunk.Symbols.Any(s => s.Equals(symbol, StringComparison.OrdinalIgnoreCase) || s.EndsWith(":" + symbol, StringComparison.OrdinalIgnoreCase)))
    score += 100;
   else if (chunk.Symbols.Any(s => s.Contains(symbol, StringComparison.OrdinalIgnoreCase)))
    score += 55;
   else if (chunk.Title.Contains(symbol, StringComparison.OrdinalIgnoreCase))
    score += 40;
   else if (chunk.Text.Contains(symbol, StringComparison.OrdinalIgnoreCase))
    score += 15;
   else
    return 0;
  }

  if (terms.Length > 0)
  {
   int termScore = 0;
   foreach (string t in terms)
   {
    int hit = 0;
    if (chunk.Title.Equals(t, StringComparison.OrdinalIgnoreCase)) hit += 40;
    else if (chunk.Title.Contains(t, StringComparison.OrdinalIgnoreCase)) hit += 20;
    if (chunk.Breadcrumb.Contains(t, StringComparison.OrdinalIgnoreCase)) hit += 10;
    if (chunk.Symbols.Any(s => s.Contains(t, StringComparison.OrdinalIgnoreCase))) hit += 25;
    if (chunk.RequirementIds.Any(r => r.Equals(t, StringComparison.OrdinalIgnoreCase))) hit += 35;
    if (chunk.Text.Contains(t, StringComparison.OrdinalIgnoreCase)) hit += 8;
    if (hit == 0) return 0;
    termScore += hit;
   }
   score += termScore;
  }
  return score;
 }

 private static (IReadOnlyList<GraphNode> Nodes, IReadOnlyList<GraphEdge> Edges) LoadGraphNeighbors(
  ResolvedBuild build,
  IReadOnlyList<QueryMatch> selected,
  string? reqId,
  string? symbol)
 {
  string graphPath = Path.Combine(build.OutputRoot, "_docforge", "knowledge-graph.json");
  if (!File.Exists(graphPath)) return ([], []);
  try
  {
   using var doc = JsonDocument.Parse(File.ReadAllText(graphPath));
   var root = doc.RootElement;
   var allNodes = root.TryGetProperty("nodes", out var nEl)
    ? JsonSerializer.Deserialize<GraphNode[]>(nEl.GetRawText(), ConfigurationJson.Options) ?? []
    : [];
   var allEdges = root.TryGetProperty("edges", out var eEl)
    ? JsonSerializer.Deserialize<GraphEdge[]>(eEl.GetRawText(), ConfigurationJson.Options) ?? []
    : [];

   var seeds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   bool entityFocused = !string.IsNullOrEmpty(reqId) || !string.IsNullOrEmpty(symbol);
   if (!string.IsNullOrEmpty(reqId)) seeds.Add("req:" + reqId);
   foreach (var m in selected)
   {
    if (!entityFocused) seeds.Add("page:" + m.Chunk.Route);
    foreach (string r in m.Chunk.RequirementIds) if (string.IsNullOrEmpty(reqId) || r.Equals(reqId, StringComparison.OrdinalIgnoreCase)) seeds.Add("req:" + r);
    foreach (string s in m.Chunk.Symbols) seeds.Add("sym:" + s);
   }
   if (!string.IsNullOrEmpty(symbol))
   {
    foreach (var n in allNodes.Where(n => n.Kind == "symbol" && n.Label.Contains(symbol, StringComparison.OrdinalIgnoreCase)))
     seeds.Add(n.Id);
   }

   var relatedEdges = allEdges
    .Where(e => seeds.Contains(e.From) || seeds.Contains(e.To))
    .OrderBy(e => e.From, StringComparer.Ordinal)
    .ThenBy(e => e.Relation, StringComparer.Ordinal)
    .ThenBy(e => e.To, StringComparer.Ordinal)
    .ToArray();
   var nodeIds = new HashSet<string>(seeds, StringComparer.OrdinalIgnoreCase);
   foreach (var e in relatedEdges) { nodeIds.Add(e.From); nodeIds.Add(e.To); }
   var relatedNodes = allNodes
    .Where(n => nodeIds.Contains(n.Id))
    .OrderBy(n => n.Id, StringComparer.Ordinal)
    .ToArray();
   return (relatedNodes, relatedEdges);
  }
  catch (JsonException)
  {
   return ([], []);
  }
 }
}
