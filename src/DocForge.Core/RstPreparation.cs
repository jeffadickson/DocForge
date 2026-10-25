using System.Text.RegularExpressions;
namespace DocForge;
public static class RstPreparation
{
 public static SourceText Prepare(SourceText source, DiagnosticBag diagnostics)
 {
  bool orphan=source.IsOrphan;bool nosearch=source.ExcludeFromSearch;bool initialMetadata=true;
  var substitutions = new Dictionary<string,string>(source.Substitutions, StringComparer.Ordinal);
  var namedLinks=new Dictionary<string,string>(source.NamedLinks,StringComparer.Ordinal);
  var definitions = new HashSet<int>(); int? literalScope = null; int fence = 0;
  for (int i = 0; i < source.Lines.Count; i++)
  {
   string line = source.Lines[i].Text, trimmed = line.TrimStart(); int indent = line.Length - trimmed.Length, ticks = trimmed.TakeWhile(c => c == (char)96).Count();
   if (ticks >= 3) { fence = fence == 0 ? ticks : ticks >= fence ? 0 : fence; continue; }
   if (fence > 0) continue;
   if (literalScope is int scope && (trimmed.Length == 0 || indent > scope)) continue;
   literalScope = null;
   if (Regex.IsMatch(trimmed, @"^\.\.\s+(code|code-block|sourcecode|parsed-literal)::") || (!trimmed.StartsWith(".. ", StringComparison.Ordinal) && trimmed.EndsWith("::", StringComparison.Ordinal))) { literalScope = indent; continue; }
   if(initialMetadata&&trimmed==":orphan:"){orphan=true;definitions.Add(i);continue;}
   if(initialMetadata&&trimmed==":nosearch:"){nosearch=true;definitions.Add(i);continue;}
   if(trimmed.Length>0)initialMetadata=false;
   var named=Regex.Match(trimmed,@"^\.\.\s+_([^:]+):\s+(.+)$");
   if(named.Success){string name=NamedReferences.Normalize(named.Groups[1].Value);if(!namedLinks.TryAdd(name,NamedReferences.Destination(named.Groups[2].Value.Trim(),source.Lines[i],source)))diagnostics.Add(new("DOC_RST_LINK_DUPLICATE",$"Duplicate named reference: {name}",Source:source.Position(i,0)));definitions.Add(i);continue;}
   if(RstImageSubstitutions.TryRead(source,i,out string imageName,out string imageMarkdown,out int nextImage)){if(!substitutions.TryAdd(imageName,imageMarkdown))diagnostics.Add(new("DOC_RST_SUBSTITUTION_DUPLICATE",$"Duplicate substitution: {imageName}",Source:source.Position(i,0)));while(i<nextImage){definitions.Add(i);i++;}i--;continue;}
   var replacement = Regex.Match(trimmed, @"^\.\.\s+\|([^|]+)\|\s+replace::\s*(.*)$");
   if (replacement.Success) {
    if (!substitutions.TryAdd(replacement.Groups[1].Value, replacement.Groups[2].Value)) diagnostics.Add(new("DOC_RST_SUBSTITUTION_DUPLICATE", $"Duplicate substitution: {replacement.Groups[1].Value}", Source: source.Position(i, 0)));
    definitions.Add(i);
   }
  }
  var output = new List<MappedLine>(); int? footnoteIndent = null; fence = 0; literalScope = null;
  for (int i = 0; i < source.Lines.Count; i++)
  {
   var line = source.Lines[i]; string trimmed = line.Text.TrimStart(); int indent = line.Text.Length - trimmed.Length, ticks = trimmed.TakeWhile(c => c == (char)96).Count();
   if (ticks >= 3) { fence = fence == 0 ? ticks : ticks >= fence ? 0 : fence; output.Add(line); continue; }
   if (fence > 0 || literalScope is int scope && (trimmed.Length == 0 || indent > scope)) { output.Add(line); continue; }
   literalScope = null;
   if (Regex.IsMatch(trimmed, @"^\.\.\s+(code|code-block|sourcecode|parsed-literal)::") || (!trimmed.StartsWith(".. ", StringComparison.Ordinal) && trimmed.EndsWith("::", StringComparison.Ordinal))) { literalScope = indent; output.Add(line); continue; }
   if (definitions.Contains(i)) continue;
   if (trimmed.StartsWith(".. |", StringComparison.Ordinal)) diagnostics.Add(new("DOC_RST_SUBSTITUTION_UNSUPPORTED", "Only single-line replace substitutions are supported natively.", Source: source.Position(i, 0)));
   var footnote = Regex.Match(trimmed, @"^\.\.\s+\[([0-9]+|#[\w-]+)\]\s*(.*)$");
   if (footnote.Success) { string id = footnote.Groups[1].Value.TrimStart('#'); output.Add(line with { Text = new string(' ', indent) + "[^" + id + "]: " + footnote.Groups[2].Value }); footnoteIndent = indent; continue; }
   if (footnoteIndent is int note && (trimmed.Length == 0 || indent > note)) { output.Add(line with { Text = new string(' ', note + 4) + trimmed, ColumnOffset = line.ColumnOffset + indent - note - 4 }); continue; }
   footnoteIndent = null;
   output.Add(line with { Text = Regex.Replace(line.Text, @"\[([0-9]+|#[\w-]+)\]_", m => "[^" + m.Groups[1].Value.TrimStart('#') + "]") });
  }
  return source with { Lines = output, IsOrphan=orphan, ExcludeFromSearch=nosearch, Substitutions = substitutions, NamedLinks=NamedReferences.Resolve(namedLinks,diagnostics,source.Position(0,0)) };
 }
 public static string Substitute(string text, IReadOnlyDictionary<string,string> replacements) => Regex.Replace(text, @"\|([^|]+)\|", m => replacements.TryGetValue(m.Groups[1].Value, out var value) ? value : m.Value);
}
