using NUnit.Framework;
using DocForge.Tests;
using AngleSharp.Html.Parser;
using System.Text.Json.Nodes;
namespace DocForge.NUnitTests;
public sealed class ReviewPrintIds
{
 [Test]public async Task ChapterNamespacesPreserveEveryHtmlIdReference()
 {
  var p=new TestProject();string content="# Chapter\n\n<div id='region' aria-labelledby='caption' aria-describedby='note'><span id='caption'>Caption</span><span id='note'>Note</span><label for='field'>Field</label><input id='field' list='choices'><datalist id='choices'></datalist><table><tr><th id='column'>Column</th><td headers='column'>Value</td></tr></table><a href='#region' data-id='region'>Local</a></div>";
  p.Write("docs/index.md",content);p.Write("docs/guide.md",content);p.Configure(c=>c["book"]=new JsonObject{["title"]="Manual",["chapters"]=new JsonArray("index.md","guide.md"),["printHtml"]=true,["epub"]=false});
  Assert.That((await p.Build()).Success,Is.True);var doc=new HtmlParser().ParseDocument(p.ReadOutput("_docforge/book/print.html"));
  var ids=doc.QuerySelectorAll("[id]").Select(e=>e.Id).ToArray();Assert.That(ids.Distinct().Count(),Is.EqualTo(ids.Length));
  foreach(var article in doc.QuerySelectorAll("article")){
   foreach(var element in article.QuerySelectorAll("*"))foreach(string attr in new[]{"for","list","headers","aria-labelledby","aria-describedby"})if(element.GetAttribute(attr) is {} value)foreach(string id in value.Split(' '))Assert.That(article.QuerySelectorAll("[id]").Any(e=>e.Id==id),Is.True,attr+"="+id);
   Assert.That(article.QuerySelector("a")!.GetAttribute("href"),Is.EqualTo("#"+article.QuerySelector("div")!.Id));Assert.That(article.QuerySelector("a")!.GetAttribute("data-id"),Is.EqualTo("region"));
  }
 }
}
