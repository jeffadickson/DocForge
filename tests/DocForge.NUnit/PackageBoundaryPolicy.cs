using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class PackageBoundaryPolicy
{
 [Test]public async Task DevelopmentCoverageToolsDoNotShipInNativePackage(){var p=new TestProject();string output=Path.Combine(p.Root,"packages");var pack=await ProcessRunner.Dotnet(Suite.Root,"pack","src/DocForge.Cli/DocForge.Cli.csproj","-c","Release","--no-build","--no-restore","-o",output);Assert.That(pack.ExitCode,Is.Zero,pack.Output+pack.Error);using var zip=System.IO.Compression.ZipFile.OpenRead(Directory.GetFiles(output,"*.nupkg").Single());foreach(string tool in new[]{"nunit","coverlet","reportgenerator","testhost"})Assert.That(zip.Entries.Any(e=>Path.GetFileName(e.FullName).Contains(tool,StringComparison.OrdinalIgnoreCase)),Is.False,tool);Assert.That(zip.Entries.Any(e=>e.FullName.EndsWith("/DocForge.Core.dll",StringComparison.Ordinal)),Is.True);}

}
