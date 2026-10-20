using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class EvoApiXmlBlocks
{
 static string Render(string xml)=>ApiDocumentation.Render(new("M:A.Run","Run","void Run()",xml,new("api.cs",1,1)),new());
 [Test]public void ParameterReferencesRetainNames(){string html=Render("<member><summary>Use <paramref name=\"value\"/> and <typeparamref name=\"T\"/>.</summary></member>");Assert.That(html,Does.Contain("<code>value</code>"));Assert.That(html,Does.Contain("<code>T</code>"));}
 [Test]public void ParagraphsRemainSeparate(){string html=Render("<member><summary><para>First.</para><para>Second.</para></summary></member>");Assert.That(html,Does.Contain("<p>First.</p><p>Second.</p>"));Assert.That(html,Does.Not.Contain("<p><p>"));}
 [Test]public void MultilineCodeKeepsWhitespace(){string html=Render("<member><example><code>if (a &lt; b)\n    Run();</code></example></member>");Assert.That(html,Does.Contain("<pre><code>if (a &lt; b)\n    Run();</code></pre>"));}
}
