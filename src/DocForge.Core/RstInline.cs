using System.Text.RegularExpressions;
namespace DocForge;
public static class RstInline
{
 public static string Convert(string text, SourcePosition source, DiagnosticBag diagnostics, IReadOnlyDictionary<string,string>? substitutions = null,IReadOnlyDictionary<string,string>? namedLinks=null,string? documentPath=null,string docsetPrefix="")
 {
  return string.Concat(Regex.Split(text,@"(\x60\x60.*?\x60\x60)").Select((part,index)=>index%2==1?part:ConvertMarkup(part,source,diagnostics,substitutions,namedLinks,documentPath??source.Path,docsetPrefix)));
 }
 private static string ConvertMarkup(string text,SourcePosition source,DiagnosticBag diagnostics,IReadOnlyDictionary<string,string>? substitutions,IReadOnlyDictionary<string,string>? namedLinks,string documentPath,string docsetPrefix)
 {
  if(substitutions is not null)foreach(Match replacement in Regex.Matches(text,@"\|([^|]+)\|"))if(!substitutions.ContainsKey(replacement.Groups[1].Value))diagnostics.Add(new("DOC_RST_SUBSTITUTION_MISSING",$"Substitution is missing: {replacement.Groups[1].Value}",Source:source));
  if (substitutions is not null) text = RstPreparation.Substitute(text, substitutions);
  text = Regex.Replace(text, @"\x60([^\x60<>]+)\s+<([^<>]+)>\x60_{1,2}", m => "[" + m.Groups[1].Value.Trim() + "](" + m.Groups[2].Value + ")");
  if(namedLinks is not null)text=NamedReferences.Inline(text,namedLinks,source,diagnostics);
  return Regex.Replace(text, @":([\w:+-]+):\x60([^\x60]+)\x60", m => {
   string role = m.Groups[1].Value, target = m.Groups[2].Value, title = target;
   var explicitTitle = Regex.Match(target, @"^(.*?)\s*<([^<>]+)>$"); if (explicitTitle.Success) { title = explicitTitle.Groups[1].Value.Trim(); target = explicitTitle.Groups[2].Value; }
   if(role is "emphasis" or "strong" or "title-reference" or "literal" or "code"){
    string safe=target.Replace("*","\\*").Replace("_","\\_");
    if(role is "literal" or "code"){string ticks=new((char)96,Math.Max(1,target.Split((char)96).Length));return ticks+" "+target+" "+ticks;}
    return role=="strong"?"**"+safe+"**":"*"+safe+"*";
   }
   if(role=="abbr"){
    var abbreviation=Regex.Match(target,@"^(.+?)\s+\((.+)\)$");
    return abbreviation.Success?"<abbr title=\""+HtmlRenderer.Escape(abbreviation.Groups[2].Value)+"\">"+HtmlRenderer.Escape(abbreviation.Groups[1].Value)+"</abbr>":HtmlRenderer.Escape(target);
   }
   string? kind = role switch { "ref" => "label", "doc" => "doc", "term" => "term", "numref" => "figure-title", "confval" => "confval", _ => null };
   if (role == "doc" && !explicitTitle.Success) kind = "doc-title";
   if(role=="ref" && !explicitTitle.Success)kind="label-title";
   if(role=="doc")try{target=RstDocTargets.Normalize(target,documentPath,docsetPrefix);}catch(DocForgeException e){diagnostics.Add(e.Diagnostic with{Source=source});return m.Value;}
   if (kind is null && RstDomains.Roles.TryGetValue(role, out var domainRole)) {
    string[] domain = domainRole.Split(':', 2); return "[" + RstDirectiveEngine.Label(title) + "](xref:" + domain[0] + ":" + domain[1] + ":" + Uri.EscapeDataString(target) + ")";
   }
   if (kind is null) { diagnostics.Add(new("DOC_RST_ROLE_UNSUPPORTED", $"Unsupported role: {role}", Source: source)); return m.Value; }
   return "[" + title.Replace("[", "\\[").Replace("]", "\\]") + "](xref:std:" + kind + ":" + Uri.EscapeDataString(target) + ")";
  });
 }
}
