using System.Globalization;
namespace DocForge.Build;
public sealed record JobInterval(string Name,DateTimeOffset Started,DateTimeOffset Finished){public double Seconds=>(Finished-Started).TotalSeconds;}
public static class JobTimeline
{
 static readonly string[] Names=["requirements","documentation","evidence-index","audit","tests"];
 static DateTimeOffset Timestamp(string path){Data.Require(File.Exists(path),"Missing check receipt: "+Path.GetFileName(path));string value=File.ReadAllText(path).Trim();Data.Require(DateTimeOffset.TryParseExact(value,["O","yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'"],CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out var time),"Invalid check timestamp: "+Path.GetFileName(path));return time;}
 public static void Write(string directory){var checks=Read(directory);Data.Write(Path.Combine(directory,"scheduling.json"),new{schemaVersion=1,checks,elapsedSeconds=(checks.Max(c=>c.Finished)-checks.Min(c=>c.Started)).TotalSeconds,peakConcurrentChecks=Peak(checks),scope="Observed job intervals only; not a throughput comparison."});}
 public static int Peak(IEnumerable<JobInterval> checks){int active=0,peak=0;foreach(var point in checks.Where(c=>c.Finished>c.Started).SelectMany(c=>new[]{(When:c.Started,Delta:1),(When:c.Finished,Delta:-1)}).OrderBy(e=>e.When).ThenBy(e=>e.Delta)){active+=point.Delta;peak=Math.Max(peak,active);}return peak;}
 public static JobInterval[] Read(string directory){var checks=Names.Select(name=>new JobInterval(name,Timestamp(Path.Combine(directory,name+"-started.txt")),Timestamp(Path.Combine(directory,name+"-finished.txt")))).ToArray();foreach(var check in checks)Data.Require(check.Finished>=check.Started,"Check finished before it started: "+check.Name);return checks;}
}