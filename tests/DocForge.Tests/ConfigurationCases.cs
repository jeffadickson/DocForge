namespace DocForge.Tests;
public static class ConfigurationCases
{
 public static void Register()
 {
  Suite.Add("configuration discovery never searches ancestors", ["DOC-031", "DOC-032"], () => {
   var p = new TestProject(); string child = Path.Combine(p.Root, "child"); Directory.CreateDirectory(child);
   Expect.Error("DOC_CONFIG_MISSING", () => ResolvedBuild.Load(child, CommandLine.Parse(["build"])));
   var actual = ResolvedBuild.Load(child, CommandLine.Parse(["build", "--config", "../docforge.json"])); Expect.Equal(p.Root, actual.Directory);
  });
  Suite.Add("schema and unknown fields fail closed", ["DOC-033", "DOC-041"], () => {
   var p = new TestProject(); p.Write("docforge.json", "{}"); Expect.Error("DOC_CONFIG_JSON", () => p.Load());
   p.Write("docforge.json", "{\"schemaVersion\":2}"); Expect.Error("DOC_CONFIG_VERSION", () => p.Load());
   p.Write("docforge.json", "{\"schemaVersion\":1,\"typo\":true}"); Expect.Error("DOC_CONFIG_JSON", () => p.Load());
   p.Write("docforge.json", "{\"schemaVersion\":1,\"python\":{\"enabled\":false,\"enabled\":true}}"); Expect.Error("DOC_CONFIG_DUPLICATE", () => p.Load());
  });
  Suite.Add("native defaults and CLI precedence", ["DOC-034", "DOC-035"], () => {
   var p = new TestProject(); p.Write("docforge.json", "{\"schemaVersion\":1}"); var b = p.Load("--strict");
   Expect.True(b.Config.Strict); Expect.True(b.StrictOverride); Expect.Equal("local", b.Config.Project); Expect.Equal("current", b.Config.Version); Expect.Equal("en", b.Config.Locale);
   Expect.Equal("/", b.Config.BasePath); Expect.Equal("index.md", b.Config.Navigation![0].Page); Expect.True(!b.Config.Python.Enabled);
  });
  Suite.Add("mode combinations and applicability", ["DOC-086", "DOC-087"], () => {
   var p = new TestProject(); p.Write("docforge.json", "{\"schemaVersion\":1,\"python\":{\"enabled\":true}}"); Expect.Error("DOC_CONFIG_MODE", () => p.Load());
   p.Write("docforge.json", "{\"schemaVersion\":1,\"python\":{\"enabled\":false,\"timeoutSeconds\":0}}"); Expect.Error("DOC_CONFIG_APPLICABILITY", () => p.Load());
   p.Write("docforge.json", "{\"schemaVersion\":1,\"mode\":\"sphinx\",\"python\":{\"enabled\":true,\"executable\":\"python\",\"environmentLock\":\"lock.json\",\"timeoutSeconds\":10},\"navigation\":[]}"); Expect.Error("DOC_CONFIG_APPLICABILITY", () => p.Load());
  });
  Suite.Add("initialization never overwrites existing content", ["DOC-036", "DOC-001"], () => {
   var p = new TestProject(); string before = File.ReadAllText(p.ConfigPath); Expect.Error("DOC_INIT_EXISTS", () => ProjectInitializer.Create(p.Root)); Expect.Equal(before, File.ReadAllText(p.ConfigPath));
  });
  Suite.Add("command line rejects repeated and malformed options", ["DOC-037", "DOC-008"], () => {
   Expect.Error("DOC_CLI_DUPLICATE", () => CommandLine.Parse(["build","--strict","--strict"]));
   Expect.Error("DOC_CLI_PORT", () => CommandLine.Parse(["serve","--port","0"]));
   Expect.Error("DOC_CLI_OPTION", () => CommandLine.Parse(["build","--config"]));
  });
 }
}
