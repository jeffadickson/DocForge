using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocForge;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;

public sealed class FlagshipSuiteTests
{
 [Test]
 public async Task RequirementsSpecAndReqForgeDsseAuditAndCrossLinks()
 {
  var p = new TestProject();
  p.Write("specs/core.sdoc", """
   [DOCUMENT]
   TITLE: Core Spec

   [REQUIREMENT]
   UID: SYS-001
   TITLE: Deterministic Pipeline
   STATUS: Active
   STATEMENT: >>>
   The pipeline shall produce deterministic outputs.
   <<<
   RATIONALE: Verified via CI closure runs.
   """);
  p.Write("specs/ext.md", """
   # Extended Spec

   ### [SYS-002@v2] Encrypted Attestation
   - **Parent:** `SYS-001`
   - **Tags:** `security`, `audit`
   - **Verification:** Verify DSSE signature and digest.

   Every closure seal shall be cryptographically signed.
   """);
  p.Write("specs/extra.rst", """
   .. req:: Hardware Witnessing
      :id: SYS-003
      :version: v1
      :links: SYS-001
      :tags: embedded

      Bare-metal targets shall emit witnessed traces.
   """);

  // Build a signed DSSE-shaped ReqForge bundle payload
  string predicateJson = JsonSerializer.Serialize(new
  {
   predicate = new
   {
    requirements = new object[]
    {
     new {
      id = "SYS-001", version = "v1", tier = "T3_WITNESSED", required_tier = "T3",
      coverage = new { covered_lines = 10, total_lines = 10 },
      anchors = new object[] {
       new { kind = "impl", file = "src/engine.rs", line = 42, symbol = "run_pipeline", language = "rust" }
      }
     },
     new {
      id = "SYS-002", version = "v2", tier = "T4_PROVEN", required_tier = "T3",
      coverage = new { percent = 100.0 },
      anchors = new object[] {
       new { kind = "formal", file = "rtl/seal.sv", line = 18, symbol = "p_seal_valid", language = "systemverilog" }
      }
     },
     new {
      id = "SYS-003", version = "v1", tier = "T3_WITNESSED", required_tier = "T2",
      coverage = new { percent = 95.5 },
      anchors = new object[] {
       new { kind = "verify", file = "fw/test.rs", line = 9, symbol = "hil_witness", language = "rust" }
      }
     }
    }
   }
  });
  string dsseJson = JsonSerializer.Serialize(new
  {
   payloadType = "application/vnd.in-toto+json",
   payload = Convert.ToBase64String(Encoding.UTF8.GetBytes(predicateJson)),
   signatures = new[] { new { keyid = "ci-ed25519", sig = "dGVzdA==" } }
  });
  p.Write("evidence/seal.dsse.json", dsseJson);

  p.Write("src/Service.cs", """
   namespace Demo;
   /// <summary>Executes the deterministic pipeline.</summary>
   /// <satisfies id="SYS-001@v1" />
   public sealed class PipelineService
   {
    /// <summary>Runs the pipeline.</summary>
    /// <satisfies id="SYS-002@v2" />
    public void Run() {}
   }
   """);
  p.Write("docs/index.md", """
   # Architecture {#home}

   See [SYS-001](xref:req:item:SYS-001) and [SYS-002](xref:req:item:SYS-002).
   """);

  p.Configure(c =>
  {
   c["strict"] = true;
   c["requirements"] = new JsonObject
   {
    ["sources"] = new JsonArray("specs/core.sdoc", "specs/ext.md", "specs/extra.rst"),
    ["reqForgeBundle"] = "evidence/seal.dsse.json",
    ["output"] = "requirements/index.md",
    ["minTier"] = "T3",
    ["failOnStale"] = true,
    ["failOnOrphanTraces"] = true
   };
   c["api"] = new JsonObject
   {
    ["sources"] = new JsonArray("src/Service.cs"),
    ["references"] = new JsonArray(typeof(object).Assembly.Location),
    ["output"] = "api/reference.md",
    ["sourceBaseUrl"] = "https://github.com/example/demo/blob/main"
   };
   c["navigation"] = new JsonArray(
    new JsonObject { ["page"] = "index.md" },
    new JsonObject { ["page"] = "requirements/index.md" },
    new JsonObject { ["page"] = "api/reference.md" });
  });

  var result = await p.Build();
  Assert.That(result.Success, Is.True, string.Join("\n", result.Diagnostics));

  string reqHtml = p.ReadOutput("requirements/index.html");
  Assert.That(reqHtml, Does.Contain("SYS-001"));
  Assert.That(reqHtml, Does.Contain("SYS-002"));
  Assert.That(reqHtml, Does.Contain("SYS-003"));
  Assert.That(reqHtml, Does.Contain("T4_PROVEN"));
  Assert.That(reqHtml, Does.Contain("T3_WITNESSED"));
  Assert.That(reqHtml, Does.Contain("run_pipeline"));
  Assert.That(reqHtml, Does.Contain("p_seal_valid"));
  Assert.That(reqHtml, Does.Contain("PipelineService"));

  string apiHtml = p.ReadOutput("api/reference.html");
  Assert.That(apiHtml, Does.Contain("req-tier-t3"));
  Assert.That(apiHtml, Does.Contain("req-tier-t4"));
  Assert.That(apiHtml, Does.Contain("/requirements/index.html#req-sys-001"));
  Assert.That(apiHtml, Does.Contain("https://github.com/example/demo/blob/main/src/Service.cs#L"));

  string indexHtml = p.ReadOutput("index.html");
  Assert.That(indexHtml, Does.Contain("/requirements/index.html#req-sys-001"));

  var audit = JsonNode.Parse(p.ReadOutput("_docforge/requirements-audit.json"))!;
  Assert.That(audit["summary"]!["total"]!.GetValue<int>(), Is.EqualTo(3));
  Assert.That(audit["summary"]!["t4Proven"]!.GetValue<int>(), Is.EqualTo(1));
  Assert.That(audit["summary"]!["t3Witnessed"]!.GetValue<int>(), Is.EqualTo(2));
  Assert.That(audit["summary"]!["policyPassed"]!.GetValue<bool>(), Is.True);
  Assert.That(audit["summary"]!["sealSignatures"]!.GetValue<int>(), Is.EqualTo(1));
 }

 [Test]
 public async Task RequirementsPolicyGatesCatchTierViolationStalenessAndOrphanTraces()
 {
  var p = new TestProject();
  p.Write("specs/spec.md", "### [REQ-100@v1] Bounded Latency\nMust complete in 10ms.\n");
  p.Write("evidence/status.json", JsonSerializer.Serialize(new
  {
   requirements = new[]
   {
    new { id = "REQ-100", version = "v1", tier = "T1_CLAIMED", staleness = new[] { "SPEC_CHANGED" } }
   }
  }));
  p.Write("src/Orphan.cs", """
   /// <summary>Orphan trace test.</summary>
   /// <satisfies id="REQ-999@v1" />
   public class Orphan {}
   """);
  p.Configure(c =>
  {
   c["requirements"] = new JsonObject
   {
    ["sources"] = new JsonArray("specs/spec.md"),
    ["reqForgeBundle"] = "evidence/status.json",
    ["minTier"] = "T3",
    ["failOnStale"] = true,
    ["failOnOrphanTraces"] = true
   };
   c["api"] = new JsonObject
   {
    ["sources"] = new JsonArray("src/Orphan.cs"),
    ["references"] = new JsonArray(typeof(object).Assembly.Location)
   };
  });

  var result = await p.Build();
  Assert.That(result.Success, Is.False);
  var codes = result.Diagnostics.Select(d => d.Code).ToHashSet(StringComparer.Ordinal);
  Assert.That(codes, Does.Contain("DOC_REQ_POLICY_TIER"));
  Assert.That(codes, Does.Contain("DOC_REQ_STALE"));
  Assert.That(codes, Does.Contain("DOC_REQ_ORPHAN_TRACE"));
 }

 [Test]
 public async Task CsprojAutoDiscoveryXmlIncludesAndInheritdocXPathWorkDeterministically()
 {
  var p = new TestProject();
  p.Write("lib/Demo.csproj", """
   <Project Sdk="Microsoft.NET.Sdk">
     <PropertyGroup>
       <TargetFramework>net10.0</TargetFramework>
       <DefineConstants>FEATURE_X</DefineConstants>
     </PropertyGroup>
     <ItemGroup>
       <Compile Remove="Excluded.cs" />
     </ItemGroup>
   </Project>
   """);
  p.Write("lib/SharedDocs.xml", """
   <docs>
     <member name="calc">
       <summary>External shared summary for calculator.</summary>
     </member>
   </docs>
   """);
  p.Write("lib/Base.cs", """
   namespace AutoLib;
   /// <summary>Base summary text.</summary>
   /// <remarks>Base remarks text.</remarks>
   public class BaseCalc
   {
    /// <summary>Adds two numbers.</summary>
    public virtual int Add(int a, int b) => a + b;
   }
   """);
  p.Write("lib/Derived.cs", """
   namespace AutoLib;
   /// <include file="SharedDocs.xml" path="docs/member[@name='calc']/*" />
   public class FastCalc : BaseCalc
   {
    /// <inheritdoc path="summary" />
    public override int Add(int a, int b) => a + b;
   }
   """);
  p.Write("lib/Excluded.cs", "namespace AutoLib; public class ShouldNotAppear {}");
  p.Write("lib/obj/Generated.cs", "namespace AutoLib; public class ObjShouldNotAppear {}");

  p.Configure(c =>
  {
   c["api"] = new JsonObject
   {
    ["projects"] = new JsonArray("lib/Demo.csproj"),
    ["references"] = new JsonArray(typeof(object).Assembly.Location),
    ["xmlIncludes"] = new JsonArray("lib/SharedDocs.xml"),
    ["expandInheritdoc"] = true,
    ["expandInheritdocPaths"] = true
   };
  });

  var result = await p.Build();
  Assert.That(result.Success, Is.True, string.Join("\n", result.Diagnostics));
  string apiHtml = p.ReadOutput("api/reference.html");
  Assert.That(apiHtml, Does.Contain("External shared summary for calculator."));
  Assert.That(apiHtml, Does.Contain("Adds two numbers."));
  Assert.That(apiHtml, Does.Not.Contain("ShouldNotAppear"));
  Assert.That(apiHtml, Does.Not.Contain("ObjShouldNotAppear"));
 }

 [Test]
 public async Task DoxygenXmlGeneratesPolyglotApiAndLinksRequirements()
 {
  var p = new TestProject();
  p.Write("specs/hw.md", "### [HW-001@v1] CRC Engine\nHardware CRC-8 polynomial 0x07.\n");
  p.Write("doxygen/xml/class_crc_engine.xml", """
   <?xml version="1.0" encoding="UTF-8"?>
   <doxygen version="1.10.0">
     <compounddef id="class_crc_engine" kind="class" language="C++">
       <compoundname>net::CrcEngine</compoundname>
       <briefdescription><para>Computes CRC-8 checksums. @satisfies HW-001@v1</para></briefdescription>
       <location file="include/crc.hpp" line="12"/>
       <sectiondef kind="public-func">
         <memberdef kind="function" id="class_crc_engine_1compute">
           <type>uint8_t</type>
           <definition>uint8_t net::CrcEngine::compute</definition>
           <argsstring>(const uint8_t* data, size_t len)</argsstring>
           <name>compute</name>
           <param><type>const uint8_t*</type><declname>data</declname></param>
           <param><type>size_t</type><declname>len</declname></param>
           <briefdescription><para>Compute checksum over payload. @req[impl HW-001@v1]</para></briefdescription>
           <detaileddescription><para><parameterlist kind="param"><parameteritem><parameternamelist><parametername>data</parametername></parameternamelist><parameterdescription><para>Input buffer.</para></parameterdescription></parameteritem></parameterlist></para></detaileddescription>
           <location file="include/crc.hpp" line="24"/>
         </memberdef>
       </sectiondef>
     </compounddef>
   </doxygen>
   """);
  p.Write("docs/index.md", "# Native Docs {#home}\n\nSee [compute](xref:cpp:func:net::CrcEngine::compute) and [HW-001](xref:req:item:HW-001).\n");
  p.Configure(c =>
  {
   c["strict"] = true;
   c["requirements"] = new JsonObject { ["sources"] = new JsonArray("specs/hw.md") };
   c["doxygen"] = new JsonObject
   {
    ["xmlDirectory"] = "doxygen/xml",
    ["output"] = "api/native.md",
    ["title"] = "C++ Native API",
    ["domain"] = "cpp"
   };
  });

  var result = await p.Build();
  Assert.That(result.Success, Is.True, string.Join("\n", result.Diagnostics));
  string nativeHtml = p.ReadOutput("api/native.html");
  Assert.That(nativeHtml, Does.Contain("net::CrcEngine::compute"));
  Assert.That(nativeHtml, Does.Contain("Input buffer."));
  Assert.That(nativeHtml, Does.Contain("/requirements/index.html#req-hw-001"));
  Assert.That(p.ReadOutput("index.html"), Does.Contain("/api/native.html#doxy-"));
 }

 [Test]
 public async Task AgentDocsSyntaxHighlightingMathMlMermaidAndCliAuditWork()
 {
  var p = new TestProject();
  p.Write("docs/index.md", """
   # Agentic Docs {#home}

   ## Code & Math {#code-math}

   ```rust
   // Compute token count
   pub fn count_tokens(s: &str) -> usize { s.len() / 4 }
   ```

   ```mermaid
   flowchart LR
     Spec --> Engine --> Site
   ```

   $$\frac{\alpha + 1}{\sqrt{n}} = \sum_{i=1}^{n} x_i$$
   """);
  p.Configure(c =>
  {
   c["project"] = "AgentDemo";
   c["version"] = "1.0.0";
   c["agentDocs"] = new JsonObject
   {
    ["enabled"] = true,
    ["rootLlmsTxt"] = true,
    ["summary"] = "Verified documentation for AI agents and humans."
   };
  });

  var result = await p.Build();
  Assert.That(result.Success, Is.True, string.Join("\n", result.Diagnostics));

  string html = p.ReadOutput("index.html");
  Assert.That(html, Does.Contain("df-shell"));
  Assert.That(html, Does.Contain("df-toc"));
  Assert.That(html, Does.Contain("On this page"));
  Assert.That(html, Does.Contain("tok-kw"));
  Assert.That(html, Does.Contain("tok-cmt"));
  Assert.That(html, Does.Contain("data-diagram=\"mermaid\""));
  Assert.That(html, Does.Contain("<math display=\"block\""));
  Assert.That(html, Does.Contain("<mfrac>"));
  Assert.That(html, Does.Contain("<msqrt>"));
  Assert.That(html, Does.Contain("α"));

  string llmsTxt = p.ReadOutput("llms.txt");
  Assert.That(llmsTxt, Does.Contain("# AgentDemo"));
  Assert.That(llmsTxt, Does.Contain("Verified documentation for AI agents and humans."));
  Assert.That(llmsTxt, Does.Contain("_docforge/agent-index.json"));
  Assert.That(p.ReadOutput("_docforge/llms-full.txt"), Does.Contain("count_tokens"));

  var agentIndex = JsonNode.Parse(p.ReadOutput("_docforge/agent-index.json"))!;
  Assert.That(agentIndex["estimatedTokens"]!.GetValue<int>(), Is.GreaterThan(0));

  // Verify warm vs cold build determinism
  string warmHashes = p.OutputHashes();
  Directory.Delete(p.Load().CacheRoot, true);
  Assert.That((await p.Build()).Success, Is.True);
  Assert.That(p.OutputHashes(), Is.EqualTo(warmHashes));

  // Run CLI `audit` command
  string auditOut = Path.Combine(p.Root, "audit-report.json");
  var cli = await ProcessRunner.Dotnet(p.Root, ProcessRunner.Cli, "audit", "--config", p.ConfigPath, "--diagnostics", "json", "--output", auditOut);
  Assert.That(cli.ExitCode, Is.Zero, cli.Output + cli.Error);
  Assert.That(File.Exists(auditOut), Is.True);
  var report = JsonNode.Parse(File.ReadAllText(auditOut))!;
  Assert.That(report["passed"]!.GetValue<bool>(), Is.True);
  Assert.That(report["pages"]!.GetValue<int>(), Is.GreaterThanOrEqualTo(2));
 }
}
