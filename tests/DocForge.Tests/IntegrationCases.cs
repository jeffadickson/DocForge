namespace DocForge.Tests;
public static class IntegrationCases
{
 public static void Register()
 {
  Suite.Add("equivalent Markdown and reST section labels share semantic identity",["DOC-050","DOC-097"],()=>{
   var a=new DiagnosticBag(); var md=MarkdownFrontend.Parse("index.md","/index.md","# Home {#home}",a);
   var rst=ReStructuredTextFrontend.Parse(SourceText.From("index.rst","/index.rst",".. _home:\n\nHome\n===="),a); Expect.Equal(md.Headings[0].Id,rst.Headings[0].Id); Expect.Equal(md.Headings[0].Title,rst.Headings[0].Title);
  });
  Suite.AddAsync("ordinary native builds never modify pinned input receipts",["DOC-074","DOC-064"],async()=>{
   var p=new TestProject(); p.Write("pin.receipt.json","{\"pinned\":true}"); string before=File.ReadAllText(Path.Combine(p.Root,"pin.receipt.json")); Expect.True((await p.Build()).Success); Expect.True((await p.Build()).Success); Expect.Equal(before,File.ReadAllText(Path.Combine(p.Root,"pin.receipt.json")));
  });
 }
}
