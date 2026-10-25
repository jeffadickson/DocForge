using System.Text.RegularExpressions;
namespace DocForge;
public static class RstImageSubstitutions
{
 public static bool TryRead(SourceText source,int index,out string name,out string markdown,out int next)
 {
  var line=source.Lines[index];var match=Regex.Match(line.Text.TrimStart(),@"^\.\.\s+\|([^|]+)\|\s+image::\s*(.+)$");name=markdown="";next=index+1;
  if(!match.Success)return false;
  name=match.Groups[1].Value;string url=match.Groups[2].Value.Trim();
  if(!Uri.TryCreate(url,UriKind.Absolute,out var uri)||uri.Scheme is not ("http" or "https"))throw new DocForgeException("DOC_RST_SUBSTITUTION_IMAGE","Native image substitutions currently require HTTP(S) sources.",new(line.Path,line.Line,1));
  int optionIndex=index;var options=NativeSourceReader.ReadOptions(source,ref optionIndex,line.Text.Length-line.Text.TrimStart().Length);next=optionIndex+1;
  foreach(string key in options.Keys)if(key is not ("alt" or "target"))throw new DocForgeException("DOC_RST_OPTION_UNSUPPORTED",$"Unsupported image substitution option: {key}");
  markdown="!["+RstDirectiveEngine.Label(options.GetValueOrDefault("alt")??name)+"]("+uri.AbsoluteUri.Replace("(","%28").Replace(")","%29")+")";
  if(options.TryGetValue("target",out string? target))
  {
   // Resolve relative targets at the definition, including substitutions imported from
   // another document. ContentLinks still checks existence, fragments and root confinement.
   if (string.IsNullOrWhiteSpace(target) || target.Any(char.IsControl) ||
       (Uri.TryCreate(target,UriKind.Absolute,out var destination) && !target.StartsWith('/') && destination.Scheme is not ("http" or "https")))
    throw new DocForgeException("DOC_RST_SUBSTITUTION_TARGET","Image substitution targets require a local path or HTTP(S) URL.",new(line.Path,line.Line,1));
   string resolved=NamedReferences.Destination(target,line,source);
   markdown="["+markdown+"]("+resolved.Replace(" ","%20").Replace("(","%28").Replace(")","%29")+")";
  }
  return true;
 }
}
