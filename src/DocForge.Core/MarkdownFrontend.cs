using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using System.Text;
using System.Text.RegularExpressions;
namespace DocForge;
public static class MarkdownFrontend
{
 public static MarkdownPipeline Pipeline { get; } = new MarkdownPipelineBuilder().UsePipeTables().UseFootnotes().UseGenericAttributes().Build();
 private static readonly Regex DisplayMathBraces = new(@"(?m)^(\s*\$\$)([^\n]+?)(\$\$\s*)$", RegexOptions.Compiled);
 public static DocPage Parse(string relativePath, string fullPath, string text, DiagnosticBag diagnostics, SourceText? provenance = null)
 {
  string parseText = text.Contains("$$", StringComparison.Ordinal)
   ? DisplayMathBraces.Replace(text, m => m.Groups[1].Value + m.Groups[2].Value.Replace("{", "&#123;").Replace("}", "&#125;") + m.Groups[3].Value)
   : text;
  var ast = Markdown.Parse(parseText, Pipeline);
  SourcePosition Position(int line, int column) => provenance?.Position(line, column) ?? SourceCoordinates.At(relativePath, text, line, column);
  var headings = Blocks(ast).OfType<HeadingBlock>().ToArray();
  string title = headings.Length > 0 ? Plain(headings[0].Inline) : Path.GetFileNameWithoutExtension(relativePath);
  var page = new DocPage { RelativePath = PathRules.Portable(relativePath), FullPath = fullPath, Text = text, Ast = ast, Title = title };
  string[] sourceLines = text.Replace("\r\n", "\n").Split('\n');
  var anchors = new HashSet<string>(StringComparer.Ordinal);
  foreach (var heading in headings)
  {
   string headingTitle = Plain(heading.Inline);
   var attributes = heading.GetAttributes();
   // Markdig may make duplicate HTML IDs unique. Validate the author's label
   // before accepting that rewrite, and own generated IDs independently.
   string authoredLine = sourceLines[Math.Clamp(heading.Line, 0, sourceLines.Length - 1)];
   var label = Regex.Match(authoredLine, @"(?<!\\)\{#([^\s{}]+)\}\s*#*\s*$");
   bool explicitId = label.Success;
   string id = (explicitId ? label.Groups[1].Value : Slug(headingTitle)).Normalize(NormalizationForm.FormC);
   var source = Position(heading.Line, heading.Column);
   if (!anchors.Add(id)) diagnostics.Add(new(explicitId ? "DOC_LABEL_DUPLICATE" : "DOC_ANCHOR_DUPLICATE", $"Duplicate anchor: {id}", Source: source));
   attributes.Id = id;
   page.Headings.Add(new(id, headingTitle, explicitId, source, heading.Level));
  }
  foreach (var leaf in Blocks(ast).OfType<LeafBlock>())
   foreach (var link in Inlines(leaf.Inline).OfType<LinkInline>())
    page.Links.Add(new(link, link.Url ?? "", Position(link.Line < 0 ? leaf.Line : link.Line, Math.Max(0, link.Column)), provenance?.Origin(link.Line < 0 ? leaf.Line : link.Line).FullPath ?? fullPath));
  page.Dependencies.Add(fullPath);
  if (provenance is not null) foreach (string dependency in provenance.Dependencies) page.Dependencies.Add(dependency);
  return page;
 }
 public static IEnumerable<Block> Blocks(ContainerBlock parent)
 {
  foreach (var block in parent) { yield return block; if (block is ContainerBlock container) foreach (var child in Blocks(container)) yield return child; }
 }
 public static IEnumerable<Inline> Inlines(ContainerInline? parent)
 {
  if (parent is null) yield break;
  for (var child = parent.FirstChild; child is not null; child = child.NextSibling) {
   yield return child;
   if (child is ContainerInline container) foreach (var nested in Inlines(container)) yield return nested;
  }
 }
 public static string Plain(ContainerInline? inline) => string.Concat(Inlines(inline).Select(i => i switch { LiteralInline literal => literal.Content.ToString(), CodeInline code => code.Content, HtmlEntityInline entity => entity.Transcoded.ToString(), AutolinkInline auto => auto.Url, LineBreakInline => " ", _ => "" }));
 public static string Slug(string text)
 {
  string slug = Regex.Replace(text.Normalize(NormalizationForm.FormC).ToLowerInvariant(), @"[^\p{L}\p{Nd}_\-\s]", "");
  slug = Regex.Replace(slug.Trim(), @"\s+", "-"); return slug.Length == 0 ? "section" : slug;
 }
 public static string Render(DocPage page) => Markdown.ToHtml(page.Ast, Pipeline);
}
