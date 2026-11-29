using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace DocForge;

public sealed record RustdocSymbol(
 string Id,
 string Kind,
 string QualifiedName,
 string Signature,
 string Docs,
 string? Deprecation,
 string File,
 int Line,
 IReadOnlyList<RequirementTrace> RequirementTraces);

public static class RustdocApiPages
{
 private static readonly Regex ReqTag = new(@"@req\[\s*(?<kind>impl|verify|formal|refines)\s+(?<id>[A-Za-z][A-Za-z0-9_.-]*)(?:@(?<ver>v?\d+))?[^\]]*\]", RegexOptions.Compiled | RegexOptions.IgnoreCase);
 private static readonly Regex DoxyReqTag = new(@"(?:@|\\)(?<tag>satisfies|verifies|proves|refines)\s+(?<id>[A-Za-z][A-Za-z0-9_.-]*)(?:@(?<ver>v?\d+))?", RegexOptions.Compiled | RegexOptions.IgnoreCase);

 public static (IReadOnlyList<RustdocSymbol> Symbols, string[] Files) Extract(
  ResolvedBuild build,
  InputSnapshot snapshot,
  DiagnosticBag diagnostics)
 {
  if (build.Config.Rustdoc is not { } options) return ([], []);
  var files = options.Files.Select(f => PathRules.Canonical(Path.GetFullPath(f, build.Directory))).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
  var symbols = new List<RustdocSymbol>();
  var seen = new HashSet<string>(StringComparer.Ordinal);

  foreach (string file in files)
  {
   string relFile = PathRules.Portable(Path.GetRelativePath(build.Directory, file));
   try
   {
    using var doc = JsonDocument.Parse(snapshot.ReadText(file));
    var root = doc.RootElement;
    if (!root.TryGetProperty("index", out var indexEl) || indexEl.ValueKind != JsonValueKind.Object) continue;

    var pathMap = new Dictionary<string, string>(StringComparer.Ordinal);
    if (root.TryGetProperty("paths", out var pathsEl) && pathsEl.ValueKind == JsonValueKind.Object)
    {
     foreach (var p in pathsEl.EnumerateObject())
     {
      if (p.Value.TryGetProperty("path", out var segs) && segs.ValueKind == JsonValueKind.Array)
       pathMap[p.Name] = string.Join("::", segs.EnumerateArray().Select(s => s.GetString() ?? "").Where(s => s.Length > 0));
     }
    }

    string crateName = "";
    if (root.TryGetProperty("root", out var rootIdEl))
    {
     string rootKey = rootIdEl.ValueKind == JsonValueKind.String ? rootIdEl.GetString() ?? "" : rootIdEl.GetRawText();
     if (pathMap.TryGetValue(rootKey, out var rn)) crateName = rn;
     else if (indexEl.TryGetProperty(rootKey, out var rootItem) && rootItem.TryGetProperty("name", out var nm)) crateName = nm.GetString() ?? "";
    }

    foreach (var prop in indexEl.EnumerateObject())
    {
     var item = prop.Value;
     if (item.ValueKind != JsonValueKind.Object) continue;
     if (item.TryGetProperty("visibility", out var vis) && vis.ValueKind == JsonValueKind.String && vis.GetString() != "public") continue;
     if (!item.TryGetProperty("inner", out var inner) || inner.ValueKind != JsonValueKind.Object) continue;

     var kindProp = inner.EnumerateObject().FirstOrDefault();
     if (string.IsNullOrEmpty(kindProp.Name)) continue;
     string rawKind = kindProp.Name;
     if (rawKind is not ("function" or "struct" or "enum" or "trait" or "type_alias" or "constant" or "module" or "macro")) continue;

     string name = item.TryGetProperty("name", out var nEl) && nEl.ValueKind == JsonValueKind.String ? nEl.GetString() ?? "" : "";
     string qualified = pathMap.TryGetValue(prop.Name, out var mapped) && !string.IsNullOrWhiteSpace(mapped)
      ? mapped
      : (!string.IsNullOrWhiteSpace(crateName) && !string.IsNullOrWhiteSpace(name) && name != crateName ? $"{crateName}::{name}" : name);
     if (string.IsNullOrWhiteSpace(qualified)) continue;

     string uniqueKey = $"{rawKind}:{qualified}:{prop.Name}";
     if (!seen.Add(uniqueKey)) continue;

     string docs = item.TryGetProperty("docs", out var dEl) && dEl.ValueKind == JsonValueKind.String ? dEl.GetString() ?? "" : "";
     string? dep = null;
     if (item.TryGetProperty("deprecation", out var depEl) && depEl.ValueKind == JsonValueKind.Object)
     {
      string since = depEl.TryGetProperty("since", out var sEl) && sEl.ValueKind == JsonValueKind.String ? sEl.GetString() ?? "" : "";
      string note = depEl.TryGetProperty("note", out var ntEl) && ntEl.ValueKind == JsonValueKind.String ? ntEl.GetString() ?? "" : "";
      dep = string.Join(" — ", new[] { since.Length > 0 ? $"since {since}" : "", note }.Where(x => x.Length > 0));
      if (string.IsNullOrWhiteSpace(dep)) dep = "Deprecated";
     }

     string srcFile = relFile;
     int srcLine = 1;
     if (item.TryGetProperty("span", out var spanEl) && spanEl.ValueKind == JsonValueKind.Object)
     {
      if (spanEl.TryGetProperty("filename", out var fnEl) && fnEl.ValueKind == JsonValueKind.String && fnEl.GetString() is { Length: > 0 } fn)
       srcFile = PathRules.Portable(fn);
      if (spanEl.TryGetProperty("begin", out var bgEl) && bgEl.ValueKind == JsonValueKind.Array && bgEl.GetArrayLength() > 0 && bgEl[0].TryGetInt32(out int ln))
       srcLine = ln;
     }

     string signature = BuildSignature(rawKind, name, kindProp.Value);
     var traces = ExtractTraces(docs);
     symbols.Add(new(prop.Name, NormalizeKind(rawKind), qualified, signature, docs.Trim(), dep, srcFile, Math.Max(1, srcLine), traces));
    }
   }
   catch (JsonException e)
   {
    diagnostics.Add(new("DOC_RUSTDOC_JSON", $"Invalid rustdoc JSON '{relFile}': {e.Message}", Source: new(relFile, 1, 1)));
   }
  }

  return (symbols.OrderBy(s => s.QualifiedName, StringComparer.Ordinal).ThenBy(s => s.Kind, StringComparer.Ordinal).ToArray(), files);
 }

 /// <summary>Builds a native DocForge API reference page from captured rustdoc JSON with generics, source links, and ReqForge requirement traces.</summary>
 /// <satisfies id="DF-API-003@v1" />
 public static (DocPage Page, IReadOnlyList<RustdocSymbol> Symbols)? Create(
  ResolvedBuild build,
  InputSnapshot snapshot,
  DiagnosticBag diagnostics,
  IReadOnlyDictionary<string, RequirementAuditItem>? requirements = null,
  (IReadOnlyList<RustdocSymbol> Symbols, string[] Files)? preExtracted = null)
 {
  if (build.Config.Rustdoc is not { } options) return null;
  string relative = PathRules.Portable(options.Output);
  if (!relative.EndsWith(".md", StringComparison.Ordinal) || relative.StartsWith('_'))
   throw new DocForgeException("DOC_RUSTDOC_OUTPUT", "Rustdoc output must be a portable Markdown page path outside reserved routes.");
  _ = PathRules.Confined(build.SourceRoot, relative);

  var (ordered, files) = preExtracted ?? Extract(build, snapshot, diagnostics);
  var sb = new StringBuilder();
  sb.AppendLine($"# {options.Title}").AppendLine();
  sb.AppendLine($"Generated natively from `rustdoc` JSON (`{ordered.Count}` public items, domain `{options.Domain}`).").AppendLine();

  if (ordered.Count > 0)
  {
   sb.AppendLine("## Public Item Index {#rust-symbol-index}").AppendLine();
   sb.AppendLine("| Item | Kind | Summary |");
   sb.AppendLine("| --- | --- | --- |");
   foreach (var s in ordered)
   {
    string anchor = AnchorFor(s.Kind, s.QualifiedName);
    string firstLine = s.Docs.Split('\n').FirstOrDefault(l => !string.IsNullOrWhiteSpace(l))?.Trim() ?? "";
    sb.AppendLine($"| [{EscapeCell(s.QualifiedName)}](#{anchor}) | `{EscapeCell(s.Kind)}` | {EscapeCell(firstLine)} |");
   }
   sb.AppendLine();
  }

  foreach (var s in ordered)
  {
   string anchor = AnchorFor(s.Kind, s.QualifiedName);
   sb.AppendLine($"## {EscapeHeading(s.QualifiedName)} {{#{anchor}}}").AppendLine();
   sb.AppendLine("~~~rust");
   sb.AppendLine(s.Signature);
   sb.AppendLine("~~~").AppendLine();
   if (s.Deprecation is { Length: > 0 } dep)
    sb.AppendLine($"> **Deprecated:** {EscapeCell(dep)}").AppendLine();
   if (!string.IsNullOrWhiteSpace(s.Docs))
    sb.AppendLine(s.Docs).AppendLine();
   if (options.SourceBaseUrl is { Length: > 0 } srcBase)
   {
    string trimmed = srcBase.TrimEnd('/');
    sb.AppendLine($"[View Source]({trimmed}/{Uri.EscapeDataString(s.File).Replace("%2F", "/")}#L{s.Line})").AppendLine();
   }
   else
   {
    sb.AppendLine($"- **Defined in:** `{s.File}:{s.Line}`").AppendLine();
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
  }

  var page = MarkdownFrontend.Parse(relative, Path.Combine(build.SourceRoot, relative), sb.ToString(), diagnostics);
  page.Route = UrlPaths.RouteFor(relative);
  page.Dependencies.Clear();
  foreach (string dep in files) page.Dependencies.Add(dep);
  foreach (var s in ordered)
  {
   string anchor = AnchorFor(s.Kind, s.QualifiedName);
   page.LocalSymbols.Add(new(options.Domain, s.Kind, s.QualifiedName, anchor, s.QualifiedName, new(s.File, s.Line, 1)));
  }
  return (page, ordered);
 }

 private static string AnchorFor(string kind, string qualified) => "rust-" + RenderCache.HashText($"{kind}:{qualified}")[..20];

 private static string NormalizeKind(string rawKind) => rawKind switch
 {
  "function" => "fn",
  "type_alias" => "type",
  "constant" => "const",
  "module" => "mod",
  _ => rawKind
 };

 private static string BuildSignature(string rawKind, string name, JsonElement body)
 {
  string generics = FormatGenerics(body);
  switch (rawKind)
  {
   case "function":
   {
    var prefix = new List<string> { "pub" };
    if (body.TryGetProperty("header", out var hdr) && hdr.ValueKind == JsonValueKind.Object)
    {
     if (hdr.TryGetProperty("is_const", out var ic) && ic.ValueKind == JsonValueKind.True) prefix.Add("const");
     if (hdr.TryGetProperty("is_async", out var ia) && ia.ValueKind == JsonValueKind.True) prefix.Add("async");
     if (hdr.TryGetProperty("is_unsafe", out var iu) && iu.ValueKind == JsonValueKind.True) prefix.Add("unsafe");
    }
    var inputs = new List<string>();
    string ret = "";
    var sig = body.TryGetProperty("sig", out var sEl) ? sEl : body.TryGetProperty("decl", out var dEl) ? dEl : default;
    if (sig.ValueKind == JsonValueKind.Object)
    {
     if (sig.TryGetProperty("inputs", out var inp) && inp.ValueKind == JsonValueKind.Array)
     {
      foreach (var pair in inp.EnumerateArray())
      {
       if (pair.ValueKind == JsonValueKind.Array && pair.GetArrayLength() == 2)
        inputs.Add($"{pair[0].GetString()}: {FormatType(pair[1])}");
      }
     }
     if (sig.TryGetProperty("output", out var outEl) && outEl.ValueKind != JsonValueKind.Null)
      ret = " -> " + FormatType(outEl);
    }
    return $"{string.Join(' ', prefix)} fn {name}{generics}({string.Join(", ", inputs)}){ret}";
   }
   case "struct": return $"pub struct {name}{generics}";
   case "enum": return $"pub enum {name}{generics}";
   case "trait":
   {
    bool isUnsafe = body.TryGetProperty("is_unsafe", out var iu) && iu.ValueKind == JsonValueKind.True;
    return isUnsafe ? $"pub unsafe trait {name}{generics}" : $"pub trait {name}{generics}";
   }
   case "type_alias":
   {
    string target = body.TryGetProperty("type", out var tEl) ? FormatType(tEl) : "_";
    return $"pub type {name}{generics} = {target};";
   }
   case "constant":
   {
    string ty = body.TryGetProperty("type", out var tEl) ? FormatType(tEl) : "_";
    return $"pub const {name}: {ty};";
   }
   case "module": return $"pub mod {name}";
   case "macro": return $"macro_rules! {name}";
   default: return $"pub {rawKind} {name}";
  }
 }

 private static string FormatGenerics(JsonElement body)
 {
  if (!body.TryGetProperty("generics", out var gEl) || gEl.ValueKind != JsonValueKind.Object) return "";
  if (!gEl.TryGetProperty("params", out var pEl) || pEl.ValueKind != JsonValueKind.Array || pEl.GetArrayLength() == 0) return "";
  var names = pEl.EnumerateArray()
   .Select(p => p.TryGetProperty("name", out var nm) && nm.ValueKind == JsonValueKind.String ? nm.GetString() ?? "" : "")
   .Where(n => n.Length > 0 && !n.StartsWith("impl ", StringComparison.Ordinal))
   .ToArray();
  return names.Length == 0 ? "" : $"<{string.Join(", ", names)}>";
 }

 private static string FormatType(JsonElement el)
 {
  if (el.ValueKind == JsonValueKind.String) return el.GetString() ?? "_";
  if (el.ValueKind != JsonValueKind.Object) return "_";
  if (el.TryGetProperty("primitive", out var prim) && prim.ValueKind == JsonValueKind.String) return prim.GetString() ?? "_";
  if (el.TryGetProperty("generic", out var gen) && gen.ValueKind == JsonValueKind.String) return gen.GetString() ?? "T";
  if (el.TryGetProperty("resolved_path", out var rp) && rp.ValueKind == JsonValueKind.Object)
  {
   string path = rp.TryGetProperty("path", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() ?? "_"
    : rp.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() ?? "_" : "_";
   if (rp.TryGetProperty("args", out var args) && args.ValueKind == JsonValueKind.Object && args.TryGetProperty("angle_bracketed", out var ab) && ab.TryGetProperty("args", out var aList) && aList.ValueKind == JsonValueKind.Array && aList.GetArrayLength() > 0)
   {
    var formatted = aList.EnumerateArray().Select(a => a.TryGetProperty("type", out var t) ? FormatType(t) : a.TryGetProperty("lifetime", out var l) ? l.GetString() ?? "'_" : "_");
    return $"{path}<{string.Join(", ", formatted)}>";
   }
   return path;
  }
  if (el.TryGetProperty("borrowed_ref", out var br) && br.ValueKind == JsonValueKind.Object)
  {
   string lt = br.TryGetProperty("lifetime", out var lEl) && lEl.ValueKind == JsonValueKind.String ? lEl.GetString() + " " : "";
   bool mut = (br.TryGetProperty("is_mutable", out var m1) && m1.ValueKind == JsonValueKind.True) || (br.TryGetProperty("mutable", out var m2) && m2.ValueKind == JsonValueKind.True);
   string inner = br.TryGetProperty("type", out var tEl) ? FormatType(tEl) : "_";
   return $"&{lt}{(mut ? "mut " : "")}{inner}";
  }
  if (el.TryGetProperty("slice", out var sl)) return $"[{FormatType(sl)}]";
  if (el.TryGetProperty("tuple", out var tup) && tup.ValueKind == JsonValueKind.Array)
   return $"({string.Join(", ", tup.EnumerateArray().Select(FormatType))})";
  if (el.TryGetProperty("raw_pointer", out var ptr) && ptr.ValueKind == JsonValueKind.Object)
  {
   bool mut = (ptr.TryGetProperty("is_mutable", out var m1) && m1.ValueKind == JsonValueKind.True) || (ptr.TryGetProperty("mutable", out var m2) && m2.ValueKind == JsonValueKind.True);
   string inner = ptr.TryGetProperty("type", out var tEl) ? FormatType(tEl) : "_";
   return $"*{(mut ? "mut" : "const")} {inner}";
  }
  if (el.TryGetProperty("array", out var arr) && arr.ValueKind == JsonValueKind.Object)
  {
   string inner = arr.TryGetProperty("type", out var tEl) ? FormatType(tEl) : "_";
   string len = arr.TryGetProperty("len", out var lEl) ? lEl.ToString() : "_";
   return $"[{inner}; {len}]";
  }
  return "_";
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
