namespace DocForge;
public sealed record MappedLine(string Text, string Path, string FullPath, int Line, string OriginalText, int ColumnOffset = 0);
public sealed record SourceText(string RelativePath, string FullPath, IReadOnlyList<MappedLine> Lines, IReadOnlySet<string> Dependencies)
{
 public bool IsOrphan {get;init;}
 // Search exclusion is independent of orphan navigation metadata.
 public bool ExcludeFromSearch {get;init;}
 public string DocsetPrefix {get;init;}="";
 public IReadOnlyDictionary<string,string> NamedLinks {get;init;}=new Dictionary<string,string>(StringComparer.Ordinal);
 public IReadOnlyDictionary<string,string> Substitutions { get; init; } = new Dictionary<string,string>(StringComparer.Ordinal);
 public IReadOnlyList<LocalSymbolDefinition> Symbols { get; init; } = [];
 public IReadOnlyList<NavigationEntry> Navigation { get; init; } = [];
 public int NavigationDepth { get; init; } = 1;
 public string Text => string.Join("\n", Lines.Select(l => l.Text));
 public MappedLine Origin(int line) => Lines.Count == 0 ? new("", RelativePath, FullPath, 1, "") : Lines[Math.Clamp(line, 0, Lines.Count - 1)];
 public SourcePosition Position(int line, int column)
 {
  var origin = Origin(line); var point = SourceCoordinates.At(origin.Path, origin.OriginalText, 0, Math.Max(0, column + origin.ColumnOffset)); return point with { Line = origin.Line };
 }
 public static SourceText From(string relative, string full, string text) => new(PathRules.Portable(relative), full, text.Replace("\r\n", "\n").Split('\n').Select((line, i) => new MappedLine(line, PathRules.Portable(relative), full, i + 1, line)).ToArray(), new HashSet<string>(StringComparer.Ordinal) { full });
}
