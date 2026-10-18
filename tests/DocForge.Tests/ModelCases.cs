using System.Text.Json;
namespace DocForge.Tests;
public static class ModelCases
{
 public static void Register()
 {
  Suite.Add("source coordinates count Unicode scalars", ["DOC-069", "DOC-049"], () => {
   Expect.Equal(2, SourceCoordinates.At("a\\b.md", "😀x", 0, 2).Column);
   Expect.Equal(2, SourceCoordinates.AtUtf8("a.md", "😀x", 0, 4).Column);
   Expect.Equal("a/b.md", SourceCoordinates.At("a\\b.md", "x", 0, 0).Path);
  });
  Suite.Add("symbols normalize NFC and preserve identity namespaces", ["DOC-113", "DOC-116"], () => {
   var d = new DiagnosticBag(); var index = new SymbolIndex(new BuildConfig(), d);
   Expect.Equal(index.Key("std", "label", "café"), index.Key("std", "label", "cafe\u0301"));
   Expect.True(index.Key("std", "label", "Name") != index.Key("std", "label", "name"));
   Expect.True(index.Key("std", "label", "x") != index.Key("api", "label", "x"));
  });
  Suite.Add("duplicate explicit and generated anchors are diagnosed", ["DOC-115", "DOC-117"], () => {
   var d = new DiagnosticBag(); MarkdownFrontend.Parse("a.md", "a.md", "# A {#x}\n# B {#x}", d); Expect.True(d.Items.Any(x => x.Code == "DOC_LABEL_DUPLICATE"));
   var generated = new DiagnosticBag(); MarkdownFrontend.Parse("a.md", "a.md", "# Repeat\n# Repeat", generated); Expect.True(generated.Items.Any(x => x.Code == "DOC_ANCHOR_DUPLICATE"));
  });
  Suite.Add("diagnostic envelopes sort and omit invented locations", ["DOC-067", "DOC-068"], () => {
   string json = Reporting.Serialize(new("content-failure", [new("Z", "z", Source: new("b.md", 1, 1)), new("A", "a")]));
   using var parsed = JsonDocument.Parse(json); var ds = parsed.RootElement.GetProperty("diagnostics");
   Expect.Equal("A", ds[0].GetProperty("code").GetString()); Expect.True(!ds[0].TryGetProperty("source", out _)); Expect.Equal(1, parsed.RootElement.GetProperty("schemaVersion").GetInt32());
  });
  Suite.Add("route registry rejects portability collisions", ["DOC-114", "DOC-124"], () => {
   var d = new DiagnosticBag(); var registry = new RouteRegistry(d); registry.Add("a.html", "one"); registry.Add("A.html", "two"); registry.Add("CON.html", "three");
   Expect.True(d.Items.Any(x => x.Code == "DOC_ROUTE_COLLISION")); Expect.True(d.Items.Any(x => x.Code == "DOC_ROUTE_INVALID"));
  });
 }
}
