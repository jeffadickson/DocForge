namespace DocForge.Tests;
public static class RichContentCases
{
 public static void Register()
 {
  Suite.Add("nested reST figures share one document counter",["DOC-024","DOC-013"],()=>{
   var diagnostics=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("index.rst","/index.rst","Title\n=====\n\n.. note::\n\n   .. figure:: one.png\n      :alt: First\n\n.. figure:: two.png\n   :alt: Second"),diagnostics);
   Expect.True(page.LocalSymbols.Any(s=>s.Kind=="figure" && s.Title=="Figure 1"));Expect.True(page.LocalSymbols.Any(s=>s.Kind=="figure" && s.Title=="Figure 2"));
  });
  Suite.Add("tabs and diagrams remain static accessible content",["DOC-024","DOC-105"],()=>{
   var diagnostics=new DiagnosticBag();var page=ReStructuredTextFrontend.Parse(SourceText.From("index.rst","/index.rst","Title\n=====\n\n.. tab-set::\n\n   .. tab-item:: CSharp\n\n      Example.\n\n.. mermaid::\n   :caption: Diagram\n\n   graph TD; A-->B"),diagnostics);
   string html=MarkdownFrontend.Render(page);Expect.Contains("<summary>CSharp</summary>",html);Expect.Contains("graph TD; A--&gt;B",html);Expect.True(!html.Contains("<script",StringComparison.Ordinal));Expect.True(!diagnostics.Failed(true));
  });
 }
}
