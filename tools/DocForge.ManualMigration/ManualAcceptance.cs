using AngleSharp.Html.Parser;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace DocForge.ManualMigration;

/// <summary>Independent saved expectations plus DOM checks for the pinned manual's native publication.</summary>
public static class ManualAcceptance
{
 // Normalize only typography and the two renderers' footnote marker presentation.
 public static string Normalize(string text)=>Regex.Replace(Regex.Replace(text.Replace('’','\'').Replace('“','"').Replace('”','"').Replace("…","...").Replace("\uf0c1","").Normalize(),@"\[(\d+)\]","$1"),@"\s+"," ").Trim();
 /// <summary>Preserves significant Python/YAML whitespace while permitting platform line endings.</summary>
 public static string NormalizeCode(string text)=>text.Replace("\r\n","\n").TrimEnd('\n');

 /// <summary>Rejects missing content even when a build succeeded or an HTML shell still exists.</summary>
 public static IReadOnlyList<string> Check(string repository,string output)
 {
  var differences=new List<string>();
  string example=PinnedManual.Example(repository);
  var expected=JsonSerializer.Deserialize<ExpectedManual>(File.ReadAllText(Path.Combine(example,"expected-native.json")),ConfigurationJson.Options)!;
  var actual=JsonSerializer.Deserialize<PublishedSemantics>(File.ReadAllText(Path.Combine(output,"_docforge/build.json")),ConfigurationJson.Options)!;
  differences.AddRange(BuildSemantics.Compare(expected,actual).Differences);
  var content=JsonSerializer.Deserialize<Dictionary<string,string[]>>(File.ReadAllText(Path.Combine(example,"expected-content.json")))!;
  var code=JsonSerializer.Deserialize<Dictionary<string,string[]>>(File.ReadAllText(Path.Combine(example,"expected-code.json")))!;
  var parser=new HtmlParser();
  foreach(string route in expected.Pages)
  {
   string path=PathRules.Confined(output,route);
   if(!File.Exists(path)){differences.Add("Missing published page: "+route);continue;}
   var document=parser.ParseDocument(File.ReadAllText(path));
   string text=Normalize(document.QuerySelector("main")?.TextContent??"");
   foreach(string snippet in content[route])if(!text.Contains(Normalize(snippet),StringComparison.Ordinal))differences.Add("Missing content in "+route+": "+snippet);
   var blocks=document.QuerySelectorAll("main pre").Select(p=>NormalizeCode(p.TextContent)).ToArray();
   foreach(string snippet in code[route])if(!blocks.Contains(NormalizeCode(snippet)))differences.Add("Missing code example in "+route+": "+snippet);
   string targetPrefix="std:label:"+route[..^5]+".rst#";
   foreach(string target in expected.Targets.Where(t=>t.StartsWith(targetPrefix,StringComparison.Ordinal)))if(document.GetElementById(target[targetPrefix.Length..]) is null)differences.Add("Missing rendered target: "+target);
   var urls=document.QuerySelectorAll("[href],[src]").Select(e=>e.GetAttribute("href")??e.GetAttribute("src")).ToHashSet(StringComparer.Ordinal);
   foreach(string reference in expected.References.Where(r=>r.StartsWith(route+"|",StringComparison.Ordinal)))if(!urls.Contains(reference[(route.Length+1)..]))differences.Add("Missing rendered reference: "+reference);
   if(route.StartsWith("autoapi/",StringComparison.Ordinal))
   {
    string rst=File.ReadAllText(Path.Combine(example,"generated-reference",route[8..^5]+".rst")).Replace("\r\n","\n");
    foreach(Match signature in Regex.Matches(rst,@"(?m)^\s*\.\. py:\w+:: (.+)$"))if(!text.Contains(Normalize(signature.Groups[1].Value),StringComparison.Ordinal))differences.Add("Missing API signature: "+signature.Groups[1].Value);
    foreach(Match field in Regex.Matches(rst,@"(?m)^\s*:(param|type) (\w+): (.+)$"))
    {
     string wanted=(field.Groups[1].Value=="param"?"Parameter ":"Type of ")+field.Groups[2].Value+": "+field.Groups[3].Value;
     if(!text.Contains(Normalize(wanted),StringComparison.Ordinal))differences.Add("Missing API field: "+wanted);
    }
    foreach(Match value in Regex.Matches(rst,@"(?m)^\s*:value: (.+)$"))if(!text.Contains("Value: "+value.Groups[1].Value,StringComparison.Ordinal))differences.Add("Missing API value: "+value.Groups[1].Value);
   }
   var navigation=document.QuerySelectorAll("nav[aria-label='Documentation'] > ul > li > a").Select(a=>a.GetAttribute("href")!.Replace("/en/latest/","")).ToArray();
   if(!navigation.SequenceEqual(expected.Navigation))differences.Add("Rendered navigation differs: "+route);
   if(document.QuerySelector("form[role=search] input[type=search]") is null||document.QuerySelector("a.skip[href]") is null)differences.Add("Missing native theme controls: "+route);
   // Absolute site URLs must resolve even when this document is served at an arbitrary missing URL.
   foreach(var element in document.QuerySelectorAll("a[href],img[src],script[src],link[rel=stylesheet]"))
   {
    string url=element.GetAttribute("href")??element.GetAttribute("src")??"";
    if(url.StartsWith("https://")||url.StartsWith("http://")||url.StartsWith("mailto:"))continue;
    string fragment="";int hash=url.IndexOf('#');if(hash>=0){fragment=Uri.UnescapeDataString(url[(hash+1)..]);url=url[..hash];}
    string target=route;
    if(url.Length>0){if(!url.StartsWith("/en/latest/",StringComparison.Ordinal)){differences.Add("Non-rooted resource: "+route+"|"+url);continue;}target=Uri.UnescapeDataString(url[11..].Split('?')[0]);}
    string targetPath=PathRules.Confined(output,target);
    if(!File.Exists(targetPath)){differences.Add("Missing link/resource: "+route+"|"+target);continue;}
    if(fragment.Length>0&&target.EndsWith(".html")&&parser.ParseDocument(File.ReadAllText(targetPath)).GetElementById(fragment) is null)differences.Add("Missing fragment: "+target+"#"+fragment);
   }
  }
  using var corpus=JsonDocument.Parse(File.ReadAllText(Path.Combine(repository,"tests/fixtures/real-manual/sphinx-notfound-page-1.1.0/corpus.json")));
  foreach(var asset in corpus.RootElement.GetProperty("fileHashes").EnumerateObject().Where(x=>x.Name.EndsWith(".png",StringComparison.Ordinal)||x.Name=="LICENSE"))
  {
   string route=asset.Name.StartsWith("docs/",StringComparison.Ordinal)?asset.Name[5..]:asset.Name,path=PathRules.Confined(output,route);
   if(!File.Exists(path)||RenderCache.Hash(File.ReadAllBytes(path))!=asset.Value.GetString())differences.Add("Published asset hash differs: "+route);
  }
  using var search=JsonDocument.Parse(File.ReadAllText(Path.Combine(output,"_docforge/search.json")));
  var searchPages=search.RootElement.EnumerateArray().Select(x=>x.GetProperty("url").GetString()).ToArray();
  if(!searchPages.Order(StringComparer.Ordinal).SequenceEqual(expected.Pages.Where(p=>p!="404.html").Select(p=>"/en/latest/"+p).Order(StringComparer.Ordinal)))differences.Add("Search does not contain exactly the ten non-404 pages.");
  return differences;
 }
}
