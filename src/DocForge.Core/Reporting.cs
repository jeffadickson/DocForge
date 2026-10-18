using System.Text.Json;
using System.Text.Json.Serialization;
namespace DocForge;
public sealed record OutcomeReport(string Outcome, IReadOnlyList<Diagnostic> Diagnostics, int Pages = 0, int CacheHits = 0, string? Message = null, int? RawExitCode = null, object? Details = null);
public static class Reporting
{
 private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
 public static string Serialize(OutcomeReport report) => JsonSerializer.Serialize(new {
  schemaVersion = 1, report.Outcome, diagnostics = DiagnosticOrdering.Order(report.Diagnostics).Select(d => new { d.Code, severity = d.Severity.ToString().ToLowerInvariant(), d.Message, d.Source, related = d.Related }),
  report.Pages, report.CacheHits, report.Message, report.RawExitCode, report.Details
 }, Options);
 public static void Write(OutcomeReport report, bool json, TextWriter output, TextWriter error)
 {
  if (json) { output.WriteLine(Serialize(report)); return; }
  foreach (var diagnostic in DiagnosticOrdering.Order(report.Diagnostics))
  {
   string location = diagnostic.Source is null ? "" : $"{diagnostic.Source.Path}:{diagnostic.Source.Line}:{diagnostic.Source.Column}: ";
   error.WriteLine($"{location}{diagnostic.Code}: {diagnostic.Message}");
  }
  if (report.Message is not null) output.WriteLine(report.Message);
 }
}
