using System.Text.RegularExpressions;
namespace DocForge;
public static class NamedReferences
{
 public static string Normalize(string name)=>Regex.Replace(name.Trim(),@"\s+"," ").ToLowerInvariant();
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
}
