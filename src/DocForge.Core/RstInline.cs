using System.Text.RegularExpressions;
namespace DocForge;
public static class RstInline
{
 public static string Convert(string text, SourcePosition source, DiagnosticBag diagnostics, IReadOnlyDictionary<string,string>? substitutions = null)
 {
  if (substitutions is not null) text = RstPreparation.Substitute(text, substitutions);
  text = Regex.Replace(text, @"\x60([^\x60<>]+)\s+<([^<>]+)>\x60_", m => "[" + m.Groups[1].Value.Trim() + "](" + m.Groups[2].Value + ")");
  return Regex.Replace(text, @":([\w:+-]+):\x60([^\x60]+)\x60", m => {
   string role = m.Groups[1].Value, target = m.Groups[2].Value, title = target;
   var explicitTitle = Regex.Match(target, @"^(.*?)\s*<([^<>]+)>$"); if (explicitTitle.Success) { title = explicitTitle.Groups[1].Value.Trim(); target = explicitTitle.Groups[2].Value; }
   string? kind = role switch { "ref" => "label", "doc" => "doc", "term" => "term", "numref" => "figure-title", _ => null };
   if (role == "doc" && !explicitTitle.Success) kind = "doc-title";
   if (kind is null && RstDomains.Roles.TryGetValue(role, out var domainRole)) {
    string[] domain = domainRole.Split(':', 2); return "[" + RstDirectiveEngine.Label(title) + "](xref:" + domain[0] + ":" + domain[1] + ":" + Uri.EscapeDataString(target) + ")";
   }
   if (kind is null) { diagnostics.Add(new("DOC_RST_ROLE_UNSUPPORTED", $"Unsupported role: {role}", Source: source)); return m.Value; }
   return "[" + title.Replace("[", "\\[").Replace("]", "\\]") + "](xref:std:" + kind + ":" + Uri.EscapeDataString(target) + ")";
  });
 }
}
