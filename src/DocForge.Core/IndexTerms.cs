namespace DocForge;
public static class IndexTerms
{
 public static IReadOnlyList<string> Expand(string entry)
 {
  string value=entry.Trim();
  if(value.StartsWith("single:",StringComparison.Ordinal))return [value[7..].Trim()];
  if(value.StartsWith("pair:",StringComparison.Ordinal)){
   string[] parts=value[5..].Split(';').Select(x=>x.Trim()).ToArray();
   if(parts.Length!=2||parts.Any(string.IsNullOrWhiteSpace))throw new DocForgeException("DOC_INDEX_ENTRY","pair index entries need two semicolon-separated terms.");
   return [parts[0]+"; "+parts[1],parts[1]+"; "+parts[0]];
  }
  if(value.StartsWith("triple:",StringComparison.Ordinal)){
   string[] parts=value[7..].Split(';').Select(x=>x.Trim()).ToArray();
   if(parts.Length!=3||parts.Any(string.IsNullOrWhiteSpace))throw new DocForgeException("DOC_INDEX_ENTRY","triple index entries need three semicolon-separated terms.");
   return [parts[0]+"; "+parts[1]+" "+parts[2],parts[1]+"; "+parts[2]+", "+parts[0],parts[2]+"; "+parts[0]+" "+parts[1]];
  }
  return value.Split(',').Select(x=>x.Trim()).Where(x=>x.Length>0).ToArray();
 }
}
