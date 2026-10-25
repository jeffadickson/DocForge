using AngleSharp.Html.Parser;
using System.Text.Json;
namespace DocForge.ManualMigration;

/// <summary>Checks the reference independently; bridge success never substitutes for native acceptance.</summary>
public static class BridgeAcceptance
{
 public static IReadOnlyList<string> Check(string repository,string output)
 {
  var differences=new List<string>();string example=PinnedManual.Example(repository);
  var expected=JsonSerializer.Deserialize<ExpectedManual>(File.ReadAllText(Path.Combine(example,"expected-sphinx.json")),ConfigurationJson.Options)!;
  var actual=JsonSerializer.Deserialize<PublishedSemantics>(File.ReadAllText(Path.Combine(output,"_docforge/build.json")),ConfigurationJson.Options)!;
  differences.AddRange(BuildSemantics.Compare(expected,actual).Differences);
  var content=JsonSerializer.Deserialize<Dictionary<string,string[]>>(File.ReadAllText(Path.Combine(example,"expected-content.json")))!;
  var code=JsonSerializer.Deserialize<Dictionary<string,string[]>>(File.ReadAllText(Path.Combine(example,"expected-code.json")))!;
  var apiContent=JsonSerializer.Deserialize<Dictionary<string,Dictionary<string,string[]>>>(File.ReadAllText(Path.Combine(example,"expected-sphinx-api.json")))!;
  var parser=new HtmlParser();
  foreach(string route in expected.Pages)
  {
   string path=PathRules.Confined(output,route);if(!File.Exists(path)){differences.Add("Missing reference page: "+route);continue;}
   var document=parser.ParseDocument(File.ReadAllText(path));
   string text=ManualAcceptance.Normalize(document.QuerySelector("[role=main]")?.TextContent??"");
   if(content.TryGetValue(route,out var snippets))foreach(string snippet in snippets)if(!text.Contains(ManualAcceptance.Normalize(snippet),StringComparison.Ordinal))differences.Add("Missing reference content: "+route+"|"+snippet);
   var blocks=document.QuerySelectorAll("[role=main] pre").Select(p=>ManualAcceptance.NormalizeCode(p.TextContent)).ToArray();
   if(code.TryGetValue(route,out var examples))foreach(string snippet in examples)if(!blocks.Contains(ManualAcceptance.NormalizeCode(snippet)))differences.Add("Missing reference example: "+route);
   string targetPrefix="html:id:"+route+"#";
   foreach(string target in expected.Targets.Where(t=>t.StartsWith(targetPrefix,StringComparison.Ordinal)))if(document.GetElementById(target[targetPrefix.Length..]) is null)differences.Add("Missing reference target: "+target);
   var urls=document.QuerySelectorAll("a[href]").Select(e=>e.GetAttribute("href")).ToHashSet(StringComparer.Ordinal);
   foreach(string reference in expected.References.Where(r=>r.StartsWith(route+"|",StringComparison.Ordinal)))if(!urls.Contains(reference[(route.Length+1)..]))differences.Add("Missing reference link: "+reference);
   if(apiContent.TryGetValue(route,out var objects))foreach(var (id,wanted) in objects)
   {
    var signature=document.GetElementById(id);var body=signature?.NextElementSibling;
    if(signature is null||body is null||ManualAcceptance.Normalize(signature.TextContent)!=wanted[0]||ManualAcceptance.Normalize(body.TextContent)!=wanted[1])differences.Add("Reference API object differs: "+id);
   }
   string[] order=["installation.html","configuration.html","how-it-works.html","get-involved.html","who-is-using-it.html","faq.html","autoapi/notfound/index.html"];
   var navigation=document.QuerySelectorAll(".wy-menu-vertical > ul > li > a").Select(a=>new Uri(new Uri("https://manual.invalid/en/latest/"+route),a.GetAttribute("href")!).AbsolutePath[11..]).ToArray();
   if(!navigation.SequenceEqual(order))differences.Add("Reference sidebar differs: "+route);
   foreach(var element in document.QuerySelectorAll("a[href],img[src],script[src],link[rel=stylesheet]"))
   {
    string url=element.GetAttribute("href")??element.GetAttribute("src")??"";
    var resolved=new Uri(new Uri("https://manual.invalid/en/latest/"+(route=="404.html"?"missing/nested/page.html":route)),url);
    if(resolved.Host!="manual.invalid")continue;
    if(!resolved.AbsolutePath.StartsWith("/en/latest/",StringComparison.Ordinal)){differences.Add("Reference URL outside deployment prefix: "+route+"|"+url);continue;}
    string target=Uri.UnescapeDataString(resolved.AbsolutePath[11..]);
    if(url.StartsWith('#'))target=route;
    string targetPath=PathRules.Confined(output,target);
    if(!File.Exists(targetPath)){differences.Add("Missing reference resource: "+route+"|"+url);continue;}
    if(resolved.Fragment.Length>1&&target.EndsWith(".html")&&parser.ParseDocument(File.ReadAllText(targetPath)).GetElementById(Uri.UnescapeDataString(resolved.Fragment[1..])) is null)differences.Add("Missing reference fragment: "+route+"|"+url);
   }
  }
  var api=parser.ParseDocument(File.ReadAllText(Path.Combine(output,"autoapi/notfound/index.html")));
  foreach(string child in new[]{"extension/index.html","utils/index.html"})if(api.QuerySelector("[role=main] a[href='"+child+"']") is null)differences.Add("Missing API child navigation: "+child);
  using var corpus=JsonDocument.Parse(File.ReadAllText(Path.Combine(repository,"tests/fixtures/real-manual/sphinx-notfound-page-1.1.0/corpus.json")));
  foreach(var asset in corpus.RootElement.GetProperty("fileHashes").EnumerateObject().Where(x=>x.Name.EndsWith(".png",StringComparison.Ordinal)||x.Name=="LICENSE"))
  {
   string route=asset.Name=="LICENSE"?"LICENSE":"_images/"+Path.GetFileName(asset.Name),path=PathRules.Confined(output,route);
   if(!File.Exists(path)||RenderCache.Hash(File.ReadAllBytes(path))!=asset.Value.GetString())differences.Add("Reference asset hash differs: "+route);
  }
  return differences;
 }
}
