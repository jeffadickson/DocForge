using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class NativeSyntaxPolicy
{
 [TestCase("tab-item",true)][TestCase("py:function",true)][TestCase("c:type",true)][TestCase("cpp:class",true)][TestCase("js:class",true)][TestCase("py:autodoc",false)][TestCase("autofunction",false)]public void DirectiveClaimsHaveBoundaries(string name,bool supported){Assert.That(NativeSyntax.Directive(name),Is.EqualTo(supported));}
 [TestCase("ref",true)][TestCase("numref",true)][TestCase("py:func",true)][TestCase("unknown",false)]public void RoleClaimsAreExplicit(string name,bool supported){Assert.That(NativeSyntax.Role(name),Is.EqualTo(supported));}

}
