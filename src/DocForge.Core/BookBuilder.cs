namespace DocForge;
public static class BookBuilder
{
 public static IReadOnlyList<DocPage> Chapters(ResolvedBuild build,IReadOnlyList<DocPage> pages,DiagnosticBag diagnostics)
 {
  if(build.Config.Book is not { } options)return [];
  var result=new List<DocPage>();
  foreach(string path in options.Chapters) {
   var page=pages.FirstOrDefault(p=>p.RelativePath==PathRules.Portable(path));
   if(page is null)diagnostics.Add(new("DOC_BOOK_CHAPTER",$"Missing book chapter: {path}",Source:new(Path.GetFileName(build.Document.FilePath),1,1)));
   else result.Add(page);
  }
  if(options.Epub){
   var selected=result.Select(p=>UrlPaths.Site(build.Config.BasePath,p.Route)).ToHashSet(StringComparer.Ordinal);
   foreach(var page in result)foreach(var link in page.Links){
    string url=link.Node.Url??"";if(url.Length==0 || url.StartsWith('#') || (Uri.TryCreate(url,UriKind.Absolute,out var remote) && remote.Scheme is "http" or "https" or "mailto" or "tel"))continue;
    string path=url.Split('#','?')[0];if(selected.Contains(path))continue;
    if(link.Node.IsImage && !url.StartsWith("//",StringComparison.Ordinal) && path.StartsWith(build.Config.BasePath,StringComparison.Ordinal) && StaticPaths.ContentType(path).StartsWith("image/",StringComparison.Ordinal))continue;
    diagnostics.Add(new("DOC_EPUB_RESOURCE","EPUB link targets an omitted page or unpackaged resource: "+url+". Add the page to book.chapters or use an explicit published HTTP(S) URL.",Source:link.Source));
   }
   foreach(var page in result.Where(p=>p.RelativePath.EndsWith(".rst",StringComparison.OrdinalIgnoreCase))){
    var document=new AngleSharp.Html.Parser.HtmlParser().ParseDocument(MarkdownFrontend.Render(page));
    foreach(var element in document.QuerySelectorAll("a[href],img[src]")){
     string url=element.GetAttribute(element.LocalName=="img"?"src":"href")??"";
     if(url.Length==0 || url.StartsWith('#') || (Uri.TryCreate(url,UriKind.Absolute,out var remote)&&remote.Scheme is "http" or "https" or "mailto" or "tel"))continue;
     if(selected.Contains(url.Split('#','?')[0]))continue;
     if(element.LocalName=="img" && page.Links.Any(l=>l.Node.IsImage && l.Node.Url==url))continue;
     diagnostics.Add(new("DOC_EPUB_RESOURCE","EPUB rendered HTML targets an unpackaged resource or unsupported scheme: "+url,Source:new(page.RelativePath,1,1)));
    }
   }
  }
  return result;
 }
 public static async Task WriteAsync(ResolvedBuild build,IReadOnlyList<DocPage> chapters,string output,CancellationToken token)
 {
  if(build.Config.Book is not { } options)return;
  string directory=Path.Combine(output,"_docforge","book"); Directory.CreateDirectory(directory);
  if(options.Epub)await EpubBook.WriteAsync(build,chapters,directory,token);
  if(options.PrintHtml)await File.WriteAllTextAsync(Path.Combine(directory,"print.html"),PrintBook.Render(build,chapters),token);
  await File.WriteAllTextAsync(Path.Combine(directory,"chapters.json"),System.Text.Json.JsonSerializer.Serialize(new {schemaVersion=1,options.Title,chapters=chapters.Select(p=>new{p.RelativePath,p.Route,p.Title})},ConfigurationJson.Options),token);
 }
}
