namespace DocForge.Build;
public sealed class BuildArguments
{
 public string Command { get; }
 readonly Dictionary<string,string> values=new(StringComparer.Ordinal);
 public BuildArguments(string[] args)
 {
  Command=args.FirstOrDefault()??"help";
  if(!new[]{"help","requirements-closure","requirements","evidence-index","audit","capture","source-check","report","verify-artifacts","documentation","release-pair"}.Contains(Command))throw new ArgumentException("Unknown command: "+Command);
    string[] extra=Command switch {"requirements"=>["--generate"],"evidence-index"=>["--output"],"audit"=>["--ref"],"capture" or "source-check" or "report" or "verify-artifacts"=>["--directory"],"release-pair"=>["--directory","--baseline-ref","--jobs"],_=>[]};
  for(int i=1;i<args.Length;i++){
   string key=args[i];if(key!="--root"&&!extra.Contains(key))throw new ArgumentException("Unsupported option for "+Command+": "+key);
   if(values.ContainsKey(key))throw new ArgumentException("Duplicate option: "+key); if(key=="--generate"){values.Add(key,"true");continue;} if(i+1>=args.Length||args[i+1].StartsWith("--",StringComparison.Ordinal))throw new ArgumentException("Missing value for "+key); values[key]=args[++i];
  }
 }
 public string Root=>Path.GetFullPath(Get("--root",Directory.GetCurrentDirectory()));
 public string PathOption(string key,string fallback)=>Path.GetFullPath(Get(key,fallback),Root);
 public int Jobs {
  get {string text=Get("--jobs",Environment.ProcessorCount.ToString(System.Globalization.CultureInfo.InvariantCulture));if(!int.TryParse(text,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int jobs)||jobs is <1 or >1024)throw new ArgumentException("Jobs must be an integer from 1 to 1024.");return jobs;}
 }
 public string Get(string key,string fallback)=>values.GetValueOrDefault(key,fallback);
 public bool Has(string key)=>values.ContainsKey(key);
}
