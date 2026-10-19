namespace DocForge;
public sealed record ExternalTarget(string Url, string Title, string Dependency);
public sealed class ExternalSymbols
{
 private readonly Dictionary<(string,string,string),List<ExternalTarget>> targets = [];
 public static ExternalSymbols Load(ResolvedBuild build, InputSnapshot snapshot)
 {
  var index = new ExternalSymbols();
  foreach (var input in build.Config.Inventories) {
   string path = PathRules.Canonical(Path.GetFullPath(input.Path,build.Directory)); var data = SphinxInventory.Read(snapshot.ReadBytes(path));
   if (data.Project != input.Project || data.Version != input.Version) throw new DocForgeException("DOC_INVENTORY_IDENTITY",$"Inventory identity mismatch: {input.Name}");
   foreach (var item in data.Objects) {
    var key = (item.Domain.Normalize(),item.Kind.Normalize(),(input.Name + "/" + item.Name).Normalize());
    if (!index.targets.TryGetValue(key,out var values)) index.targets[key] = values = [];
    if (!Uri.TryCreate(new Uri(input.BaseUrl),item.Uri,out var url) || url.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(url.UserInfo)) throw new DocForgeException("DOC_INVENTORY_URL",$"Unsafe inventory URL: {item.Name}");
    values.Add(new(url.AbsoluteUri,item.DisplayName,path));
   }
  }
  return index;
 }
 public ExternalTarget? Find(string domain,string kind,string name,SourcePosition source,DiagnosticBag diagnostics)
 {
  if (!targets.TryGetValue((domain.Normalize(),kind.Normalize(),name.Normalize()),out var values)) { diagnostics.Add(new("DOC_REF_MISSING",$"Unknown external target: {domain}:{kind}:{name}",Source:source));return null; }
  if (values.Count != 1) { diagnostics.Add(new("DOC_REF_AMBIGUOUS",$"Ambiguous external target: {name}",Source:source)); return null; }
  return values[0];
 }
}
