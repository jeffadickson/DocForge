using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocForge;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;

public sealed class FuzzAndMutationTests
{
 [Test]
 public void FuzzSyntaxHighlighterAndMathMlNeverThrowsOrLeaksXss()
 {
  var rng = new Random(unchecked((int)0xD0CF076E));
  string[] langs = ["csharp", "rust", "cpp", "python", "systemverilog", "bash", "powershell", "json", "toml", "yaml", "xml", "mermaid", "math"];
  string[] fragments =
  [
   "<script>alert(1)</script>",
   "\"unclosed string\\",
   "'lifetime 'a /* unclosed comment",
   "// comment with <img> & <svg onload=x>",
   "\\frac{\\alpha}{\\sqrt{\\beta + 1}}",
   "\\frac{}{",
   "{{{{{{{{}}}}",
   "$$\\sum_{i=1}^{n} x_i^2$$",
   "key: \"val\" # comment\n[section]\n",
   "pub async unsafe fn foo<'a, T>(x: &'a [u8]) -> Result<T, ()>",
   "always_ff @(posedge clk) if (!rst_n) q <= 0;",
   "\0\u0001\u0007\uFFFD\t\r\n"
  ];

  for (int i = 0; i < 200; i++)
  {
   string lang = langs[rng.Next(langs.Length)];
   var sb = new StringBuilder();
   int parts = rng.Next(1, 7);
   for (int j = 0; j < parts; j++) sb.Append(fragments[rng.Next(fragments.Length)]).Append('\n');
   string raw = sb.ToString();
   string inputHtml = $"<pre><code class=\"language-{lang}\">{HtmlRenderer.Escape(raw)}</code></pre><p>$${HtmlRenderer.Escape(raw)}$$</p>";

   string rendered = SyntaxHighlighter.EnhanceHtml(inputHtml);
   Assert.That(rendered, Does.Not.Contain("<script>"), $"Raw <script> leaked on iteration {i} ({lang})");
   Assert.That(rendered, Does.Not.Contain("onload=x>"), $"Raw event handler leaked on iteration {i} ({lang})");
  }
 }

 [Test]
 public async Task FuzzRequirementEngineDoxygenAndRustdocNeverCrashOrExpandDtd()
 {
  var rng = new Random(0x5EED2026);
  string[] sdocFuzz =
  [
   "[REQUIREMENT]\nUID: A-1\nSTATEMENT: >>>\nunclosed",
   "[REQUIREMENT]\nRELATIONS:\n- TYPE: Parent\n  VALUE: MISSING\nUID: A-2\n",
   "[[SECTION]]\n:::::\n[REQUIREMENT]\nUID: \nTITLE: \n",
   "### r[BAD@] Missing ver\n<!-- broken -->\n<!-- parent: -->\n"
  ];
  string[] xxeBombs =
  [
   "<?xml version=\"1.0\"?><!DOCTYPE foo [<!ENTITY xxe SYSTEM \"file:///etc/passwd\">]><doxygen><compounddef id=\"a\"><compoundname>&xxe;</compoundname></compounddef></doxygen>",
   "<doxygen><compounddef id=\"b\" kind=\"class\"><sectiondef><memberdef kind=\"function\" id=\"m1\"><unclosed>",
   "not xml at all <<<>>>"
  ];
  string[] badRustdoc =
  [
   "{ \"index\": { \"1\": { \"visibility\": \"public\", \"inner\": { \"function\": { \"sig\": { \"inputs\": [[\"a\", { \"borrowed_ref\": { \"type\": { \"slice\": { \"tuple\": [123, null] } } } }]] } } } } } }",
   "{ \"root\": \"missing\", \"index\": [], \"paths\": null }",
   "{ not valid json"
  ];

  for (int i = 0; i < 30; i++)
  {
   var p = new TestProject();
   p.Write("docs/index.md", "# Fuzz {#home}\n");
   p.Write("specs/fuzz.sdoc", sdocFuzz[rng.Next(sdocFuzz.Length)] + "\n" + new string('x', rng.Next(0, 64)));
   p.Write("specs/fuzz.md", sdocFuzz[rng.Next(sdocFuzz.Length)]);
   p.Write("evidence/bad.json", i % 3 == 0 ? "{\"payloadType\":\"dsse\",\"payload\":\"!!!not-base64!!!\"}" : "{\"requirements\":\"wrong-shape\"}");
   p.Write("doxygen/xml/fuzz.xml", xxeBombs[i % xxeBombs.Length]);
   p.Write("rustdoc/fuzz.json", badRustdoc[i % badRustdoc.Length]);
   p.Configure(c =>
   {
    c["requirements"] = new JsonObject
    {
     ["sources"] = new JsonArray("specs/fuzz.sdoc", "specs/fuzz.md"),
     ["reqForgeBundle"] = "evidence/bad.json"
    };
    c["doxygen"] = new JsonObject { ["xmlDirectory"] = "doxygen/xml" };
    c["rustdoc"] = new JsonObject { ["files"] = new JsonArray("rustdoc/fuzz.json") };
   });

   // Must never throw unhandled exceptions or expand DTD entities
   BuildResult? result = null;
   Assert.DoesNotThrowAsync(async () => result = await p.Build());
   Assert.That(result, Is.Not.Null);
   if (result!.Success)
   {
    string nativeHtml = p.ReadOutput("api/native.html");
    Assert.That(nativeHtml, Does.Not.Contain("root:x:0:0"), "XXE DTD entity must never expand");
   }
  }
 }

 [Test]
 public async Task FuzzAgentQueryNeverCrashesAndRespectsBudget()
 {
  var p = new TestProject();
  p.Write("docs/index.md", "# Home {#home}\n\n## Section Alpha {#alpha}\nAlpha details with tokens.\n\n## Section Beta {#beta}\nBeta details with tokens.\n");
  Assert.That((await p.Build()).Success, Is.True);

  string[] weirdTerms = ["alpha", ".*", "(a+)+$", "[unclosed", "\\\\//", "🚀🔥", "a b c d e f g", "NONEXISTENT_XYZ_999"];
  var build = p.Load();
  foreach (string term in weirdTerms)
  {
   var res = AgentQuery.Execute(build, term, null, null, maxTokens: 64);
   Assert.That(res.MaxTokens, Is.EqualTo(64));
   if (res.Matches.Count > 1)
    Assert.That(res.UsedTokens, Is.LessThanOrEqualTo(64));
  }
  Assert.Throws<DocForgeException>(() => AgentQuery.Execute(build, null, null, null, 500));
  Assert.Throws<DocForgeException>(() => AgentQuery.Execute(build, "alpha", null, null, 10));
 }

 [TestCase("T2_EXECUTED", "T3", false, Description = "Mutant below minTier must fail")]
 [TestCase("T3_WITNESSED", "T3", true, Description = "Exact minTier boundary must pass")]
 [TestCase("T4_PROVEN", "T3", true, Description = "Above minTier must pass")]
 [TestCase("WAIVED", "T3", true, Description = "Explicit waiver satisfies tier gate")]
 public async Task MutationBoundariesAreKilledOnRequirementTierPolicy(string achievedTier, string minTier, bool expectedPass)
 {
  var p = new TestProject();
  p.Write("docs/index.md", "# Home {#home}\n");
  p.Write("specs/spec.md", "### r[MUT-001@v1] Policy Boundary\nThe system shall enforce exact tier ordering.\n");
  p.Write("evidence/bundle.json", JsonSerializer.Serialize(new
  {
   requirements = new[] { new { id = "MUT-001", version = "v1", tier = achievedTier } }
  }));
  p.Configure(c =>
  {
   c["requirements"] = new JsonObject
   {
    ["sources"] = new JsonArray("specs/spec.md"),
    ["reqForgeBundle"] = "evidence/bundle.json",
    ["minTier"] = minTier
   };
  });

  var result = await p.Build();
  Assert.That(result.Success, Is.EqualTo(expectedPass), $"achieved={achievedTier}, min={minTier}");
  if (!expectedPass)
   Assert.That(result.Diagnostics.Select(d => d.Code), Does.Contain("DOC_REQ_POLICY_TIER"));
 }

 [Test]
 public async Task MutationBoundaryKillsOrphanRustdocTraceWhenFailOnOrphanTracesEnabled()
 {
  var p = new TestProject();
  p.Write("docs/index.md", "# Home {#home}\n");
  p.Write("specs/spec.md", "### r[KNOWN-001@v1] Known Req\nValid requirement.\n");
  p.Write("rustdoc/orphan.json", """
   {
     "root": 0,
     "index": {
       "1": {
         "id": 1,
         "name": "bad_fn",
         "visibility": "public",
         "docs": "@req[impl GHOST-999@v1]",
         "span": { "filename": "src/lib.rs", "begin": [5, 0], "end": [8, 1] },
         "inner": { "function": { "header": {}, "generics": { "params": [] }, "sig": { "inputs": [], "output": null } } }
       }
     },
     "paths": { "1": { "crate_id": 0, "path": ["demo", "bad_fn"], "kind": "function" } }
   }
   """);
  p.Configure(c =>
  {
   c["requirements"] = new JsonObject
   {
    ["sources"] = new JsonArray("specs/spec.md"),
    ["failOnOrphanTraces"] = true
   };
   c["rustdoc"] = new JsonObject { ["files"] = new JsonArray("rustdoc/orphan.json") };
  });

  var result = await p.Build();
  Assert.That(result.Success, Is.False);
  Assert.That(result.Diagnostics.Select(d => d.Code), Does.Contain("DOC_REQ_ORPHAN_TRACE"));
 }
}
