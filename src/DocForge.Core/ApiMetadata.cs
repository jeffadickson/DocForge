namespace DocForge;
public static class ApiMetadata
{
 public static Task WriteAsync(IReadOnlyList<DocPage> pages,string output,CancellationToken token)=>File.WriteAllTextAsync(Path.Combine(output,"_docforge","api.json"),System.Text.Json.JsonSerializer.Serialize(new{schemaVersion=1,pages=pages.Where(p=>p.ApiMembers.Count>0).Select(p=>new{p.Route,members=p.ApiMembers})},ConfigurationJson.Options),token);
}
