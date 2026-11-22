using System.Xml;
using System.Xml.Linq;
namespace DocForge;
public sealed record RequirementTrace(string Kind,string Id,string? Version,string? Note);
public static class ApiDocumentation
{
 /// <summary>Renders C# XML documentation comments and ReqForge requirement closure tags into safe HTML.</summary>
 /// <satisfies id="DOC-098@v1" />
 /// <satisfies id="DOC-101@v1" />
 public static string Render(ApiMember member,DiagnosticBag diagnostics)
 {
  if (string.IsNullOrWhiteSpace(member.Xml)) { diagnostics.Add(new("DOC_API_COMMENT_MISSING",$"Missing XML comment: {member.Id}",Severity.Warning,member.Source)); return ""; }
  try {
   using var reader=XmlReader.Create(new StringReader(member.Xml),new XmlReaderSettings { DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=1024*1024 });
   var root=XElement.Load(reader); var result=new System.Text.StringBuilder();
   foreach (var node in root.Elements()) {
    if (node.Name.LocalName=="summary") result.AppendLine("<div class=\"api-summary\">"+Inline(node)+"</div>");
    else if(node.Name.LocalName=="exception")result.AppendLine("<section><strong>exception <code>"+HtmlRenderer.Escape((string?)node.Attribute("cref")??"(unspecified type)")+"</code></strong><div>"+Inline(node)+"</div></section>");
    else if (node.Name.LocalName is "remarks" or "returns" or "value" or "example" or "param" or "typeparam") result.AppendLine("<section><strong>"+HtmlRenderer.Escape(node.Name.LocalName+" "+(string?)node.Attribute("name"))+"</strong><div>"+Inline(node)+"</div></section>");
    else if(node.Name.LocalName=="seealso")result.AppendLine("<p>See also: "+Inline(new XElement("span",new XElement(node)))+"</p>");
    else if (TryParseRequirement(node) is { } req) result.AppendLine(RenderRequirement(req));
    else if(node.Name.LocalName=="include")diagnostics.Add(new("DOC_API_INCLUDE_UNSUPPORTED","Expand XML include files before extraction; external files are never opened implicitly.",Severity.Warning,member.Source));
    else if (node.Name.LocalName=="inheritdoc") diagnostics.Add(new("DOC_API_INHERITDOC_UNSUPPORTED",$"Explicit inherited comments require expansion before extraction: {member.Id}",Severity.Warning,member.Source));
   }
   return result.ToString();
  } catch(XmlException e) { diagnostics.Add(new("DOC_API_XML",e.Message,Source:member.Source)); return ""; }
 }
 public static IReadOnlyList<RequirementTrace> RequirementTraces(string xml)
 {
  if(string.IsNullOrWhiteSpace(xml))return [];
  try { using var reader=XmlReader.Create(new StringReader(xml),new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=1024*1024});
   return XElement.Load(reader).Elements().Select(TryParseRequirement).Where(r=>r is not null).Cast<RequirementTrace>().ToArray();
  } catch(XmlException) { return []; }
 }
 private static RequirementTrace? TryParseRequirement(XElement node)
 {
  string? kind=node.Name.LocalName switch {
   "satisfies"=>"impl", "verifies"=>"verify", "proves"=>"formal", "refines"=>"refines",
   "req"=>((string?)node.Attribute("kind")??"impl").Trim().ToLowerInvariant(),
   _=>null
  };
  if(kind is null)return null;
  string rawId=((string?)node.Attribute("id")??"").Trim();
  if(string.IsNullOrWhiteSpace(rawId))return null;
  string id=rawId; string? version=((string?)node.Attribute("version"))?.Trim();
  int at=rawId.IndexOf('@');
  if(at>0){ id=rawId[..at].Trim(); if(string.IsNullOrWhiteSpace(version))version=rawId[(at+1)..].Trim(); }
  if(string.IsNullOrWhiteSpace(id))return null;
  string? note=string.IsNullOrWhiteSpace(node.Value)?null:node.Value.Trim();
  return new(kind,id,string.IsNullOrWhiteSpace(version)?null:version,note);
 }
 private static string RenderRequirement(RequirementTrace req)
 {
  string label=req.Version is { Length: > 0 }?$"{req.Id}@{req.Version}":req.Id;
  string note=req.Note is { Length: > 0 }?" — "+HtmlRenderer.Escape(req.Note):"";
  return $"<div class=\"api-requirement\" data-req-kind=\"{HtmlRenderer.Escape(req.Kind)}\" data-req-id=\"{HtmlRenderer.Escape(req.Id)}\"><span class=\"req-badge req-{HtmlRenderer.Escape(req.Kind)}\">{HtmlRenderer.Escape(req.Kind)}</span> <code>{HtmlRenderer.Escape(label)}</code>{note}</div>";
 }
 public static IReadOnlyList<string> References(string xml,bool includeExceptions=false)
 {
  if(string.IsNullOrWhiteSpace(xml))return [];
  try { using var reader=XmlReader.Create(new StringReader(xml),new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=1024*1024});
   return XElement.Load(reader).Descendants().Where(e=>(e.Name.LocalName is "see" or "seealso") || (includeExceptions && e.Name.LocalName=="exception")).Select(e=>(string?)e.Attribute("cref")).Where(v=>!string.IsNullOrWhiteSpace(v)).Cast<string>().Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
  } catch(XmlException) { return []; }
 }
 public static IReadOnlyList<(string Url,string Title)> ExternalReferences(string xml,DiagnosticBag diagnostics,SourcePosition source)
 {
  if(string.IsNullOrWhiteSpace(xml))return [];
  try{
   using var reader=XmlReader.Create(new StringReader(xml),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=1024*1024});
   var result=new List<(string,string)>();var root=XElement.Load(reader);
   foreach(var node in root.Descendants().Where(e=>e.Name.LocalName is "see" or "seealso").Where(e=>e.Attribute("href") is not null)){
    string value=node.Attribute("href")!.Value;
    if(!Uri.TryCreate(value,UriKind.Absolute,out var uri) || uri.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(uri.UserInfo)){diagnostics.Add(new("DOC_LINK_SCHEME","API documentation href must be an HTTP(S) URL without credentials.",Source:source));continue;}
    result.Add((uri.AbsoluteUri,string.IsNullOrWhiteSpace(node.Value)?uri.AbsoluteUri:node.Value));
   }
   return result.Distinct().ToArray();
  }catch(XmlException){return [];}
 }
 private static string Inline(XContainer element) => string.Concat(element.Nodes().Select(n=>n switch {
  XText text=>HtmlRenderer.Escape(text.Value),
  XElement e when e.Name.LocalName is "see" or "seealso" && e.Attribute("cref") is { } cref => "<code>"+HtmlRenderer.Escape(e.Value.Length>0?e.Value:cref.Value)+"</code>",
  XElement e when e.Name.LocalName is "paramref" or "typeparamref" => "<code>"+HtmlRenderer.Escape((string?)e.Attribute("name")??"")+"</code>",
  XElement e when e.Name.LocalName=="para" => "<p>"+Inline(e)+"</p>",
  XElement e when e.Name.LocalName=="code" => "<pre><code>"+HtmlRenderer.Escape(e.Value)+"</code></pre>",
  XElement e when e.Name.LocalName=="c" => "<code>"+HtmlRenderer.Escape(e.Value)+"</code>",
  XElement e=>Inline(e), _=>""
 }));
}
