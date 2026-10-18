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
