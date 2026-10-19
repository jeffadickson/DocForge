using NUnit.Framework;
using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class EpubContainerPolicy
{
 [Test]public async Task MimetypeIsFirstAndUncompressed(){var p=new TestProject();var b=p.Load();b=b with{Document=b.Document with{Config=b.Config with{Book=new("Book",["index.md"],Epub:true)}}};var page=MarkdownFrontend.Parse("index.md","/index.md","# Book",new());page.Route="index.html";string output=Path.Combine(p.Output,"_docforge/book");Directory.CreateDirectory(output);await EpubBook.WriteAsync(b,[page],output,CancellationToken.None);byte[] bytes=File.ReadAllBytes(Path.Combine(output,"manual.epub"));Assert.That(BitConverter.ToUInt16(bytes,8),Is.Zero);using var zip=System.IO.Compression.ZipFile.OpenRead(Path.Combine(output,"manual.epub"));Assert.That(zip.Entries[0].FullName,Is.EqualTo("mimetype"));using var reader=new StreamReader(zip.Entries[0].Open());Assert.That(reader.ReadToEnd(),Is.EqualTo("application/epub+zip"));}

}
