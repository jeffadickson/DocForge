using NUnit.Framework;
using DocForge.Tests;
using AngleSharp.Html.Parser;
namespace DocForge.NUnitTests;
public sealed class ReviewControlIds
{
 [TestCase(false)][TestCase(true)]public async Task AuthoredAnchorsStayStableAndControlsStayUnique(bool themed)
 {
  var p=new TestProject();p.Write("docs/index.md","# Home {#home}\n\n## Main {#main}\n\n## Query {#search-query}\n\n## Results {#search-results}\n\n## Search {#docforge-search}");
  if(themed){p.Write("theme/docforge-theme.json","{\"schemaVersion\":1,\"engineContract\":1}");p.Write("theme/style.css","");p.Write("theme/page.html","<!doctype html><html><head>{{publicationHead}}</head><body><a class='skip' href='#main'>Skip</a>{{search}}<main id='main'>{{content}}</main></body></html>");p.Configure(c=>c["theme"]=new System.Text.Json.Nodes.JsonObject{["path"]="theme"});}
  p.Configure(c=>c["publishing"]=new System.Text.Json.Nodes.JsonObject{["siteUrl"]="https://example.test/",["variants"]=new System.Text.Json.Nodes.JsonArray()});
  Assert.That((await p.Build()).Success,Is.True);
  var doc=new HtmlParser().ParseDocument(p.ReadOutput("index.html"));var ids=doc.All.Where(e=>e.HasAttribute("id")).Select(e=>e.Id).ToArray();Assert.That(ids.Distinct(StringComparer.Ordinal).Count(),Is.EqualTo(ids.Length));
  foreach(string id in new[]{"main","search-query","search-results","docforge-search"})Assert.That(doc.GetElementById(id)!.TagName,Does.StartWith("H"));
  Assert.That(doc.Head!.QuerySelector("link[rel=canonical]")!.GetAttribute("href"),Is.EqualTo("https://example.test/index.html"));
  var form=doc.QuerySelector("form[role=search]")!;var input=form.QuerySelector("input")!;Assert.That(form.QuerySelector("label")!.GetAttribute("for"),Is.EqualTo(input.Id));Assert.That(doc.QuerySelector("script[data-form]")!.GetAttribute("data-form"),Is.EqualTo(form.Id));
  Assert.That(doc.QuerySelector("a.skip")!.GetAttribute("href"),Is.EqualTo("#"+doc.QuerySelector("main")!.Id));
 }
}

