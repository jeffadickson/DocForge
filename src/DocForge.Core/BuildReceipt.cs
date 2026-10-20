namespace DocForge;
public static class BuildReceipt
{
 public static async Task WriteAsync(ResolvedBuild build,InputSnapshot snapshot,string destination,CancellationToken token)
 {
  var receipt=new {
   schemaVersion=1,builder="native",engine=EngineVersion.Value,contract=1,inputDigest=snapshot.Digest(),
   project=build.Config.Project,version=build.Config.Version,locale=build.Config.Locale,
   dependencies=new[]{new {name="Markdig",version=typeof(Markdig.Markdown).Assembly.GetName().Version?.ToString()},new {name="Roslyn.CSharp",version=typeof(Microsoft.CodeAnalysis.CSharp.CSharpCompilation).Assembly.GetName().Version?.ToString()},new {name="AngleSharp",version=typeof(AngleSharp.Html.Parser.HtmlParser).Assembly.GetName().Version?.ToString()}},
   limits=new {singleInputBytes=64*1024*1024,generationBytes=256*1024*1024,inputFiles=10000},
   implementationScope=FeatureCoverage.Current
  };
  await File.WriteAllTextAsync(Path.Combine(destination,"_docforge","receipt.json"),System.Text.Json.JsonSerializer.Serialize(receipt,ConfigurationJson.Options),token);
 }
}
