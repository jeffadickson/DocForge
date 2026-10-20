using System.Text.RegularExpressions;
namespace DocForge;
public static class NamedReferences
{
 public static string Normalize(string name)=>Regex.Replace(name.Trim().Normalize(System.Text.NormalizationForm.FormC),@"\s+"," ").ToLowerInvariant();
 public static IReadOnlyDictionary<string,string> Resolve(IReadOnlyDictionary<string,string> source,DiagnosticBag diagnostics,SourcePosition position)
 {
  var result=new Dictionary<string,string>(StringComparer.Ordinal);
  foreach(string name in source.Keys){
   string value=source[name];var seen=new HashSet<string>(StringComparer.Ordinal){name};
   while(value.EndsWith('_')&&!Uri.TryCreate(value,UriKind.Absolute,out _)){
    string alias=Normalize(value[..^1].Trim((char)96));
    if(!seen.Add(alias)||seen.Count>64){diagnostics.Add(new("DOC_RST_LINK_CYCLE",$"Cyclic named reference: {name}",Source:position));value="";break;}
    if(!source.TryGetValue(alias,out value!)){diagnostics.Add(new("DOC_RST_LINK_MISSING",$"Named reference alias is missing: {alias}",Source:position));value="";break;}
   }
   if(value.Length>0)result[name]=value;
  }
  return result;
 }
 public static string Inline(string text,IReadOnlyDictionary<string,string> names,SourcePosition source,DiagnosticBag diagnostics)
 {
  return Regex.Replace(text,@"https?://[^\s<>]+|:[\w:+-]+:\x60[^\x60]+\x60|\x60[^\x60]*<[^<>]+>\x60_|(?<phrase>\x60[^\x60]+\x60_)(?!_)|(?<simple>(?<![\w\\])[\p{L}\p{Nd}][\w.-]*_)(?![\w_])",m=>{
   string? name=m.Groups["phrase"].Success?m.Groups["phrase"].Value[1..^2]:m.Groups["simple"].Success?m.Groups["simple"].Value[..^1]:null;if(name is null)return m.Value;
   if(!names.TryGetValue(Normalize(name),out string? url)){diagnostics.Add(new("DOC_RST_LINK_MISSING",$"Named reference is missing: {name}",Source:source));return m.Value;}
   return "["+RstDirectiveEngine.Label(name)+"]("+url.Replace(" ","%20").Replace("(","%28").Replace(")","%29")+")";
  });
 }
 public static string Destination(string value,MappedLine definition,SourceText source)
 {
  if(value.EndsWith('_')||value.StartsWith('/')||value.StartsWith('#')||Uri.TryCreate(value,UriKind.Absolute,out _))return value;
  int suffix=value.IndexOfAny(['?','#']);string path=suffix<0?value:value[..suffix],tail=suffix<0?"":value[suffix..];
  string root=Path.GetDirectoryName(Path.GetFullPath(source.FullPath))!;
  foreach(string _ in PathRules.Portable(source.RelativePath).Split('/').Skip(1))root=Path.GetDirectoryName(root)!;
  string target=Path.GetFullPath(Uri.UnescapeDataString(path),Path.GetDirectoryName(Path.GetFullPath(definition.FullPath))!);
  if(!PathRules.Contains(root,target))throw new DocForgeException("DOC_RST_LINK_ROOT","Named hyperlink destination leaves the document source root.",new(definition.Path,definition.Line,1));
  return "/"+PathRules.Portable(Path.GetRelativePath(root,target))+tail;
 }
}
