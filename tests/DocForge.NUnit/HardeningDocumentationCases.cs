using DocForge.Build;
using DocForge.Tests;
using NUnit.Framework;
namespace DocForge.NUnitTests;
public sealed class HardeningDocumentationCases
{
 static TestProject Fixture(string readme){var p=new TestProject();p.Write("README.md",readme);return p;}
 [Test]public void CodeExamplesAreIgnored(){var p=Fixture("```md\n[bad](absent.md)\n```\n\n~~~md\n[bad](absent.md)\n~~~\n\n`[bad](absent.md)`\n");Assert.DoesNotThrow(()=>Documentation.Check(p.Root));}
 [Test]public void MissingReferenceDestinationFails(){var p=Fixture("[guide][ref]\n\n[ref]: missing.md\n");Assert.That(Assert.Throws<InvalidDataException>(()=>Documentation.Check(p.Root))!.Message,Does.Contain("missing.md"));}
 [Test]public void MissingImageFails(){var p=Fixture("![diagram](absent.svg)");Assert.Throws<InvalidDataException>(()=>Documentation.Check(p.Root));}
 [Test]public void AngleDestinationWithSpacesWorks(){var p=Fixture("[asset](<docs/a (b).txt>)");p.Write("docs/a (b).txt","asset");Assert.DoesNotThrow(()=>Documentation.Check(p.Root));}
 [Test]public void EncodedPathQueryAndFragmentWork(){var p=Fixture("[asset](docs/a%20b.txt?download=1#part)");p.Write("docs/a b.txt","asset");Assert.DoesNotThrow(()=>Documentation.Check(p.Root));}
 [TestCase("../escape.md")][TestCase("%2e%2e/escape.md")][TestCase("file:///tmp/outside.md")]
 public void NonRepositoryFilesFail(string destination){var p=Fixture("[bad]("+destination+")");Assert.Throws<InvalidDataException>(()=>Documentation.Check(p.Root));}
 [Test]public void RemoteLinksAreNotFetched(){var p=Fixture("[remote](https://example.invalid/absent)\n[mail](mailto:test@example.invalid)\n");Assert.DoesNotThrow(()=>Documentation.Check(p.Root));}
 [Test]public void LinkedDirectoryIsRejected(){var p=Fixture("[asset](docs/linked/asset.svg)");p.Write("outside/asset.svg","asset");Directory.CreateDirectory(Path.Combine(p.Root,"docs"));string link=Path.Combine(p.Root,"docs/linked");try{Directory.CreateSymbolicLink(link,Path.Combine(p.Root,"outside"));}catch(Exception e)when(e is UnauthorizedAccessException or PlatformNotSupportedException or IOException){Assert.Ignore("Creating directory links is unavailable: "+e.Message);}Assert.That(Assert.Throws<InvalidDataException>(()=>Documentation.Check(p.Root))!.Message,Does.Contain("linked local target"));}
}
