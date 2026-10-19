using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class CliLockPolicy
{
 [Test]public void LockRequiresWheelhouse(){var p=new TestProject();var result=CliCapture.Run("lock-python","--config",p.ConfigPath,"--diagnostics","json");Assert.That(result.Exit,Is.EqualTo(1));Assert.That(result.Output,Does.Contain("DOC_WHEELHOUSE_MISSING"));}
 [Test]public void NativeConfigCannotProbePython(){var p=new TestProject();var result=CliCapture.Run("lock-python","--config",p.ConfigPath,"--wheelhouse",p.Root,"--diagnostics","json");Assert.That(result.Exit,Is.EqualTo(1));Assert.That(result.Output,Does.Contain("DOC_PYTHON_OPT_IN"));}

}
