using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ConditionPolicy
{
 [TestCase("html or missing and other",true)][TestCase("(html or missing) and other",false)][TestCase("not missing and html",true)]
 public void OperatorsHaveDefinedPrecedence(string value,bool expected){Assert.That(TagExpression.Evaluate(value,[]),Is.EqualTo(expected));}
 [TestCase("html or (")][TestCase("missing and )")][TestCase("html ; code")][TestCase("")]public void EveryBranchIsParsed(string value){Expect.Error("DOC_ONLY_SYNTAX",()=>TagExpression.Evaluate(value,[]));}
 [Test]public void DeepExpressionsFail(){Expect.Error("DOC_ONLY_SYNTAX",()=>TagExpression.Evaluate(new string('(',100)+"html"+new string(')',100),[]));Expect.Error("DOC_ONLY_SYNTAX",()=>TagExpression.Evaluate(new string('a',16385),[]));}

}
