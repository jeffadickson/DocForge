namespace DocForge;
public static class PublicationMetadata
{
 public static async Task WriteAsync(ResolvedBuild build,string output,CancellationToken token)
 {
  await File.WriteAllTextAsync(Path.Combine(output,"_docforge","publication.json"),System.Text.Json.JsonSerializer.Serialize(new {schemaVersion=1,build.Config.Project,build.Config.Version,build.Config.Locale,build.Config.BasePath,build.Config.Publishing},ConfigurationJson.Options),token);
 }
 public static string Head(DocPage page,ResolvedBuild build)
 {
  if(build.Config.Publishing is not { } options)return "";
  string canonical=new Uri(new Uri(options.SiteUrl),UrlPaths.EncodeRoute(page.Route)).AbsoluteUri;
  return "<link rel=\"canonical\" href=\""+HtmlRenderer.Escape(canonical)+"\">";
 }
 public static string Switcher(ResolvedBuild build)
 {
  if(build.Config.Publishing is not { } options || options.Variants.Count==0)return "";
  return "<nav aria-label=\"Versions and languages\"><ul>"+string.Concat(options.Variants.Select(v=>"<li><a hreflang=\""+HtmlRenderer.Escape(v.Locale)+"\" href=\""+HtmlRenderer.Escape(v.Url)+"\""+(v.Version==build.Config.Version && v.Locale==build.Config.Locale?" aria-current=\"true\"":"")+">"+HtmlRenderer.Escape(v.Title)+"</a></li>"))+"</ul></nav>";
 }
}
