using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EvoSearchCode
{
 [Test]public async Task FencedCodeContributesSearchTerms(){var p=new TestProject();p.Write("docs/index.md","# Home {#home}\n\n```csharp\nUniqueInvocation();\n```");Assert.That((await p.Build()).Success,Is.True);var entries=System.Text.Json.JsonSerializer.Deserialize<SearchEntry[]>(p.ReadOutput("_docforge/search.json"),ConfigurationJson.Options)!;Assert.That(entries.Single(x=>x.Url.EndsWith("index.html",StringComparison.Ordinal)).Text,Does.Contain("UniqueInvocation"));Assert.That(entries[0].Text,Does.Not.Contain("<code"));}
}
