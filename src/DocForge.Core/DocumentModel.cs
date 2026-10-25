using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using System.Text;
namespace DocForge;
public sealed record SymbolKey(string Project, string Version, string Locale, string Domain, string Kind, string Name);
public sealed record HeadingInfo(string Id, string Title, bool Explicit, SourcePosition Source, int Level = 1);
public sealed record LinkInfo(LinkInline Node, string OriginalUrl, SourcePosition Source, string? OriginFullPath = null);
public sealed record LocalSymbolDefinition(string Domain, string Kind, string Name, string Anchor, string Title, SourcePosition Source, bool Alias = false);
public sealed record DocumentScope(string Project,string Version,string Locale,string Root,string Prefix);
public sealed class DocPage
{
 public required string RelativePath { get; init; }
 public required string FullPath { get; init; }
 public required string Text { get; init; }
 public required MarkdownDocument Ast { get; init; }
 public required string Title { get; init; }
 public bool IsOrphan {get;set;}
 /// <summary>Whether explicit author metadata excludes this page from generated search results.</summary>
 public bool ExcludeFromSearch {get;set;}
 public IReadOnlyList<ApiMember> ApiMembers {get;set;}=[];
 public DocumentScope? Scope { get; set; }
 public string Route { get; set; } = "";
 public List<HeadingInfo> Headings { get; } = [];
 public List<LinkInfo> Links { get; } = [];
 public List<NavigationEntry> SuggestedNavigation { get; } = [];
 public List<LocalSymbolDefinition> LocalSymbols { get; } = [];
 public int SuggestedNavigationDepth { get; set; } = 1;
 public HashSet<string> Dependencies { get; } = new(PathRules.Comparison == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
}
public static class SourceCoordinates
{
 public static SourcePosition AtUtf8(string path, string text, long line, long byteColumn)
 {
  string[] lines = text.Replace("\r\n", "\n").Split('\n'); int index = (int)Math.Clamp(line, 0, Math.Max(0, lines.Length - 1));
  byte[] encoded = Encoding.UTF8.GetBytes(lines[index]);
  int end=(int)Math.Clamp(byteColumn,0,encoded.Length),offset=0,count=0;
  while(offset<end){if(Rune.DecodeFromUtf8(encoded.AsSpan(offset,end-offset),out _,out int consumed)!=System.Buffers.OperationStatus.Done)break;offset+=consumed;count++;}
  return new(PathRules.Portable(path),index+1,count+1);
 }
 public static SourcePosition At(string path, string text, int line, int utf16Column)
 {
  string[] lines = text.Replace("\r\n", "\n").Split('\n');
  int safeLine = Math.Clamp(line, 0, Math.Max(0, lines.Length - 1));
  string value = lines[safeLine];
  int column = value[..Math.Clamp(utf16Column, 0, value.Length)].EnumerateRunes().Count() + 1;
  return new(PathRules.Portable(path), safeLine + 1, column);
 }
}
