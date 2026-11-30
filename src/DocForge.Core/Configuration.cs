using System.Text.Json;
using System.Text.Json.Serialization;
namespace DocForge;
public sealed record NavigationEntry(string Page, string? Title = null);
public sealed record PythonOptions
{
 public bool Enabled { get; init; }
 public string? Executable { get; init; }
 public string? EnvironmentLock { get; init; }
 public int TimeoutSeconds { get; init; }
}
public sealed record InventoryInput(string Name, string Path, string Sha256, string BaseUrl, string Project, string Version, string Locale);
public sealed record ApiOptions(IReadOnlyList<string>? Sources = null, IReadOnlyList<string>? References = null, string Output = "api/reference.md")
{
 public IReadOnlyList<string> Sources {get;init;}=Sources ?? [];
 public IReadOnlyList<string> References {get;init;}=References ?? [];
 public IReadOnlyList<string> Projects {get;init;}=[];
 public IReadOnlyDictionary<string,string> ReferenceLinks {get;init;}=new Dictionary<string,string>();
 public IReadOnlyList<string> ExcludeAttributes {get;init;}=[];
 public int MaxSourceBytes {get;init;}=4*1024*1024;
 public string LanguageVersion {get;init;}="default";
 public bool ExpandInheritdoc {get;init;}
 public bool ExpandInheritdocPaths {get;init;}
 public bool AutoReferences {get;init;}
 public IReadOnlyList<string> AssetsFiles {get;init;}=[];
 public IReadOnlyList<string> XmlIncludes {get;init;}=[];
 public string? SourceBaseUrl {get;init;}
 public IReadOnlyList<string> DefineConstants {get;init;}=[];
 public IReadOnlyList<string> Namespaces {get;init;}=[];
}
public sealed record RequirementsOptions
{
 public IReadOnlyList<string> Sources { get; init; } = [];
 public string? ReqForgeBundle { get; init; }
 public string Output { get; init; } = "requirements/index.md";
 public string Title { get; init; } = "Requirements Specification & Audit Register";
 public string? MinTier { get; init; }
 public bool FailOnStale { get; init; }
 public bool FailOnOrphanTraces { get; init; }
 public bool GeneratePolyglotSymbols { get; init; } = true;
}
public sealed record DoxygenOptions(string XmlDirectory, string Output = "api/native.md")
{
 public string Title { get; init; } = "Native API Reference";
 public string Domain { get; init; } = "cpp";
}
public sealed record RustdocOptions(IReadOnlyList<string> Files, string Output = "api/rust.md")
{
 public string Title { get; init; } = "Rust API Reference";
 public string Domain { get; init; } = "rust";
 public string? SourceBaseUrl { get; init; }
}
public sealed record AgentDocsOptions
{
 public bool Enabled { get; init; } = true;
 public bool RootLlmsTxt { get; init; }
 public bool MarkdownMirrors { get; init; } = true;
 public string? Summary { get; init; }
 public int MaxFullTextBytes { get; init; } = 2 * 1024 * 1024;
}
public sealed record PublicationVariant(string Version,string Locale,string Url,string Title);
public sealed record PublishingOptions(string SiteUrl,IReadOnlyList<PublicationVariant> Variants);
public sealed record BookOptions(string Title,IReadOnlyList<string> Chapters,bool PrintHtml = true,bool Epub = false);
public sealed record ComponentInput(string Root,string Prefix,string Origin,string Revision,string Sha256,string Project,string Version,string Locale);
public sealed record ThemeOptions(string Path);
public sealed record BuildConfig
{
 [JsonRequired] public int SchemaVersion { get; init; } = 1;
 public string Source { get; init; } = "docs";
 public string Output { get; init; } = "_site";
 public string Cache { get; init; } = ".docforge/cache";
 public string BasePath { get; init; } = "/";
 public string Entry { get; init; } = "index.md";
 public bool Strict { get; init; }
 public string Mode { get; init; } = "native";
 public string Project { get; init; } = "local";
 public string Version { get; init; } = "current";
 public string Locale { get; init; } = "en";
 public int NavigationDepth { get; init; } = 1;
 public IReadOnlyList<NavigationEntry>? Navigation { get; init; }
 public PythonOptions Python { get; init; } = new();
 public IReadOnlyList<InventoryInput> Inventories { get; init; } = [];
 public IReadOnlyList<PluginOptions> Plugins { get; init; } = [];
 public PublishingOptions? Publishing { get; init; }
 public BookOptions? Book { get; init; }
 public IReadOnlyList<ComponentInput> Components { get; init; } = [];
 public ApiOptions? Api { get; init; }
 public RequirementsOptions? Requirements { get; init; }
 public DoxygenOptions? Doxygen { get; init; }
 public RustdocOptions? Rustdoc { get; init; }
 public AgentDocsOptions? AgentDocs { get; init; }
 public ThemeOptions? Theme { get; init; }
 public IReadOnlyDictionary<string,string> Replacements {get;init;}=new Dictionary<string,string>();
 public IReadOnlyList<string> Tags { get; init; } = [];
 public IReadOnlyList<string> Exclude { get; init; } = [];
 public IReadOnlyList<string> IncludeRoots { get; init; } = [];
}
public sealed record ConfigurationDocument(BuildConfig Config, string FilePath, IReadOnlySet<string> DeclaredKeys, string ContentHash = "", IReadOnlySet<string>? DeclaredPythonKeys = null);
public static class ConfigurationJson
{
 public static JsonSerializerOptions Options { get; } = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, WriteIndented = true };
}
