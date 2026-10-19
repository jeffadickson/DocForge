using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class ProcessContractPolicy
{
 [Test]public async Task MissingWorkingDirectoryIsOperational(){var p=new TestProject();var error=await Expect.ErrorAsync("DOC_PROCESS_DIRECTORY",()=>ExternalProcess.RunAsync(new("missing",[],Path.Combine(p.Root,"absent"),TimeSpan.FromSeconds(1)),CancellationToken.None));Assert.That(error.Operational,Is.True);}
 [Test]public async Task InvalidBudgetDoesNotLaunch(){var p=new TestProject();await Expect.ErrorAsync("DOC_PROCESS_LIMIT",()=>ExternalProcess.RunAsync(new("missing",[],p.Root,TimeSpan.Zero),CancellationToken.None));await Expect.ErrorAsync("DOC_PROCESS_LIMIT",()=>ExternalProcess.RunAsync(new("missing",[],p.Root,TimeSpan.FromSeconds(1),CaptureCharacters:0),CancellationToken.None));}
 [Test]public async Task MissingExecutableIsOperational(){var p=new TestProject();var error=await Expect.ErrorAsync("DOC_PROCESS_LAUNCH",()=>ExternalProcess.RunAsync(new(Path.Combine(p.Root,"missing.exe"),[],p.Root,TimeSpan.FromSeconds(1)),CancellationToken.None));Assert.That(error.Operational,Is.True);}

}
