using DocForge.Build;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class BuildArgumentCases
{
 [TestCase("unknown")]
 [TestCase("documentation|--jobs|2")]
 [TestCase("capture|--directory")]
 [TestCase("capture|--directory|--root|x")]
 [TestCase("audit|--root|x|--root|y")]
 [TestCase("requirements|--generate|--generate")]
 public void InvalidOptionsFail(string args)=>Assert.Throws<ArgumentException>(()=>new BuildArguments(args.Split('|')));
 [TestCase("0")][TestCase("1025")][TestCase("-1")][TestCase("1,000")][TestCase(" 2")]
 public void InvalidWorkerBudgetFails(string jobs)=>Assert.Throws<ArgumentException>(()=>_ = new BuildArguments(["release-pair","--jobs",jobs]).Jobs);
 [Test]public void PathsUseExplicitRoot(){var root=Path.GetTempPath();var args=new BuildArguments(["capture","--root",root,"--directory","a b"]);Assert.That(args.PathOption("--directory","fallback"),Is.EqualTo(Path.Combine(root,"a b")));}
 [Test]public void GenerateDoesNotConsumeRoot(){var args=new BuildArguments(["requirements","--generate","--root",Path.GetTempPath()]);Assert.That(args.Has("--generate"),Is.True);Assert.That(args.Root,Is.EqualTo(Path.GetFullPath(Path.GetTempPath())));}
 [Test]public void DefaultCommandIsHelp()=>Assert.That(new BuildArguments([]).Command,Is.EqualTo("help"));}