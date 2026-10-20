namespace DocForge;
public static class RstDocTargets
{
 public static string Normalize(string target,string document,string prefix="")
 {
  if(string.IsNullOrWhiteSpace(target)||target.Contains(':')||target.Contains('\\'))throw new DocForgeException("DOC_DOC_PATH","Document roles require a portable docset path.");
  var boundary=prefix.Split('/',StringSplitOptions.RemoveEmptyEntries);
  var parts=(target.StartsWith('/')?prefix:PathRules.Portable(Path.GetDirectoryName(document)??"")).Split('/',StringSplitOptions.RemoveEmptyEntries).ToList();
  foreach(string part in target.Split('/',StringSplitOptions.RemoveEmptyEntries)) {
   if(part==".")continue;
   if(part==".."){if(parts.Count<=boundary.Length)throw new DocForgeException("DOC_DOC_PATH","Document reference leaves its docset.");parts.RemoveAt(parts.Count-1);}
   else parts.Add(part);
  }
  return string.Join('/',parts).Normalize();
 }
}
