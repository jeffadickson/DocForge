using System.Collections.Concurrent;
namespace DocForge;
public enum Severity { Warning, Error }
public sealed record SourcePosition(string Path, int Line, int Column);
public sealed record Diagnostic(string Code, string Message, Severity Severity = Severity.Error, SourcePosition? Source = null, IReadOnlyList<SourcePosition>? Related = null);
public sealed class DiagnosticBag
{
 private readonly ConcurrentQueue<Diagnostic> items = new();
 public void Add(Diagnostic diagnostic) => items.Enqueue(diagnostic);
 public IReadOnlyList<Diagnostic> Items => items.OrderBy(d => d.Source?.Path ?? "", StringComparer.Ordinal).ThenBy(d => d.Source?.Line ?? 0).ThenBy(d => d.Source?.Column ?? 0).ThenBy(d => d.Code, StringComparer.Ordinal).ThenBy(d => d.Message, StringComparer.Ordinal).ToArray();
 public bool Failed(bool strict) => items.Any(d => d.Severity == Severity.Error || strict);
}
public sealed class DocForgeException(string code, string message, SourcePosition? source = null, bool operational = false) : Exception(message)
{
 public Diagnostic Diagnostic { get; } = new(code, message, Source: source);
 public bool Operational { get; } = operational;
}
public static class ExitCodes
{
 public const int Success = 0, Content = 1, Operational = 2, Cancelled = 130;
}
