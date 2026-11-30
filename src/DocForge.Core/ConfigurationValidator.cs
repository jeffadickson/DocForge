namespace DocForge;
public static class ConfigurationValidator
{
 public static void Validate(ConfigurationDocument document)
 {
  var c = document.Config;
  if(c.SchemaVersion!=1 || new[]{c.Source,c.Output,c.Cache,c.Entry,c.Project,c.Version,c.Locale,c.Mode}.Any(string.IsNullOrWhiteSpace) || c.Python is null)throw new DocForgeException("DOC_CONFIG_VALUE","Schema 1, nonempty paths/identity and a Python options object are required.");
  if(c.Replacements is null||c.Replacements.Any(p=>string.IsNullOrWhiteSpace(p.Key)||p.Key.Contains('|')||p.Key.Any(char.IsControl)||p.Value is null||p.Value.Contains('\n')||p.Value.Contains('\r')))throw new DocForgeException("DOC_CONFIG_REPLACEMENTS","Replacements require visible names without pipes and single-line values.");
  if(c.Navigation?.Any(n=>n is null || string.IsNullOrWhiteSpace(n.Page))==true)throw new DocForgeException("DOC_NAV_ENTRY","Navigation entries require a page.");
  if (c.IncludeRoots is null || c.Tags is null || c.Exclude is null || c.IncludeRoots.Any(string.IsNullOrWhiteSpace) || c.Tags.Any(string.IsNullOrWhiteSpace) || c.Exclude.Any(string.IsNullOrWhiteSpace)) throw new DocForgeException("DOC_CONFIG_COLLECTION", "Include roots, tags, and exclude patterns must be nonnull arrays of nonempty strings.");
  if(c.Components is null || c.Components.Any(p=>p is null || new[]{p.Root,p.Prefix,p.Origin,p.Revision,p.Sha256,p.Project,p.Version,p.Locale}.Any(string.IsNullOrWhiteSpace) || p.Prefix.Split('/').Any(RouteRegistry.InvalidSegment) || p.Sha256.Length!=64 || !p.Sha256.All(Uri.IsHexDigit)))throw new DocForgeException("DOC_COMPONENT_CONFIG","Components require root, portable prefix, origin, pinned revision/hash and complete identity.");
  if(c.Components.Select(p=>p.Prefix.Normalize()).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=c.Components.Count)throw new DocForgeException("DOC_COMPONENT_CONFIG","Component prefixes must be unique.");
  if(c.Book is { } book && (string.IsNullOrWhiteSpace(book.Title) || book.Chapters is null || book.Chapters.Count==0 || book.Chapters.Any(string.IsNullOrWhiteSpace) || book.Chapters.Distinct(StringComparer.Ordinal).Count()!=book.Chapters.Count || (!book.PrintHtml && !book.Epub)))throw new DocForgeException("DOC_BOOK_CONFIG","Book requires title, unique ordered chapters and at least one output.");
  if(c.Publishing is { } publishing) {
   if(!Uri.TryCreate(publishing.SiteUrl,UriKind.Absolute,out var site) || site.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(site.UserInfo) || site.Query.Length>0 || site.Fragment.Length>0 || !publishing.SiteUrl.EndsWith('/'))throw new DocForgeException("DOC_PUBLISHING_URL","siteUrl requires an absolute HTTP(S) directory URL without credentials, query or fragment.");
   if(publishing.Variants is null || publishing.Variants.Any(v=>v is null || new[]{v.Version,v.Locale,v.Title,v.Url}.Any(string.IsNullOrWhiteSpace) || !Uri.TryCreate(v.Url,UriKind.Absolute,out var u) || u.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(u.UserInfo) || u.Query.Length>0 || u.Fragment.Length>0 || !v.Url.EndsWith('/')))throw new DocForgeException("DOC_PUBLISHING_VARIANTS","Publication variants require explicit version, locale, title and HTTP(S) URL.");
   if(publishing.Variants.Select(v=>(v.Version.Normalize(),v.Locale.Normalize())).Distinct().Count()!=publishing.Variants.Count)throw new DocForgeException("DOC_PUBLISHING_VARIANTS","Version/locale variants must be unique.");
  }
  if (c.Plugins is null || c.Plugins.Any(p=>p is null || string.IsNullOrWhiteSpace(p.Assembly) || string.IsNullOrWhiteSpace(p.Type) || p.Inputs is null || p.Inputs.Any(string.IsNullOrWhiteSpace))) throw new DocForgeException("DOC_PLUGIN_CONFIG","Plugins require an assembly, type and explicit input list.");
  if (c.Api is { } api && (api.Sources is null || api.References is null || api.Projects is null || api.XmlIncludes is null || api.AssetsFiles is null || (api.Sources.Count == 0 && api.Projects.Count == 0) || api.Sources.Concat(api.References).Concat(api.Projects).Concat(api.XmlIncludes).Concat(api.AssetsFiles).Any(string.IsNullOrWhiteSpace) || string.IsNullOrWhiteSpace(api.Output))) throw new DocForgeException("DOC_API_CONFIG","API extraction requires explicit sources or projects, references and a generated output path.");
  if (c.Api is { SourceBaseUrl: { } srcUrl } && (!Uri.TryCreate(srcUrl, UriKind.Absolute, out var srcUri) || srcUri.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(srcUri.UserInfo))) throw new DocForgeException("DOC_API_CONFIG", "API sourceBaseUrl must be an HTTP(S) URL without credentials.");
  if(c.Api is { } apiLinks && (apiLinks.ReferenceLinks is null || apiLinks.ReferenceLinks.Any(p=>string.IsNullOrWhiteSpace(p.Key) || !Uri.TryCreate(p.Value,UriKind.Absolute,out var uri) || uri.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(uri.UserInfo))))throw new DocForgeException("DOC_API_CONFIG","API referenceLinks require XML member IDs and HTTP(S) URLs without credentials.");
  if(c.Api is { } apiLanguage && !Microsoft.CodeAnalysis.CSharp.LanguageVersionFacts.TryParse(apiLanguage.LanguageVersion,out _))throw new DocForgeException("DOC_API_CONFIG","API languageVersion must name a supported CSharp language version.");
  if(c.Api is { } apiAttributes && (apiAttributes.ExcludeAttributes is null || apiAttributes.ExcludeAttributes.Any(string.IsNullOrWhiteSpace)))throw new DocForgeException("DOC_API_CONFIG","API excludeAttributes requires nonempty metadata names.");
  if(c.Api is { } apiBudget && apiBudget.MaxSourceBytes is < 1 or > 64*1024*1024)throw new DocForgeException("DOC_API_CONFIG","API maxSourceBytes must be 1 byte through 64 MiB.");
  if(c.Api is { } apiDefines && (apiDefines.DefineConstants is null || apiDefines.DefineConstants.Any(v=>string.IsNullOrWhiteSpace(v) || !Microsoft.CodeAnalysis.CSharp.SyntaxFacts.IsValidIdentifier(v))))throw new DocForgeException("DOC_API_CONFIG","API defineConstants must contain valid CSharp identifiers.");
  if(c.Api is { } apiScope && (apiScope.Namespaces is null || apiScope.Namespaces.Any(string.IsNullOrWhiteSpace)))throw new DocForgeException("DOC_API_CONFIG","API namespace roots must be nonempty names.");
  if (c.Requirements is { } reqs) {
   if (reqs.Sources is null || (reqs.Sources.Count == 0 && string.IsNullOrWhiteSpace(reqs.ReqForgeBundle)) || reqs.Sources.Any(string.IsNullOrWhiteSpace) || string.IsNullOrWhiteSpace(reqs.Output) || string.IsNullOrWhiteSpace(reqs.Title))
    throw new DocForgeException("DOC_REQ_CONFIG", "Requirements require at least one spec source or reqForgeBundle, plus output and title.");
   if (reqs.MinTier is { Length: > 0 } tier && tier.ToUpperInvariant() is not ("T0" or "T1" or "T2" or "T3" or "T4" or "T0_UNTRACED" or "T1_CLAIMED" or "T2_EXECUTED" or "T3_WITNESSED" or "T4_PROVEN"))
    throw new DocForgeException("DOC_REQ_CONFIG", $"Unsupported requirements minTier: {tier}");
  }
  if (c.Doxygen is { } doxy && (string.IsNullOrWhiteSpace(doxy.XmlDirectory) || string.IsNullOrWhiteSpace(doxy.Output) || string.IsNullOrWhiteSpace(doxy.Title) || string.IsNullOrWhiteSpace(doxy.Domain)))
   throw new DocForgeException("DOC_DOXYGEN_CONFIG", "Doxygen configuration requires xmlDirectory, output, title, and domain.");
  if (c.Rustdoc is { } rustdoc) {
   if (rustdoc.Files is null || rustdoc.Files.Count == 0 || rustdoc.Files.Any(string.IsNullOrWhiteSpace) || string.IsNullOrWhiteSpace(rustdoc.Output) || string.IsNullOrWhiteSpace(rustdoc.Title) || string.IsNullOrWhiteSpace(rustdoc.Domain))
    throw new DocForgeException("DOC_RUSTDOC_CONFIG", "Rustdoc configuration requires non-empty files, output, title, and domain.");
   if (rustdoc.SourceBaseUrl is { } rUrl && (!Uri.TryCreate(rUrl, UriKind.Absolute, out var rUri) || rUri.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(rUri.UserInfo)))
    throw new DocForgeException("DOC_RUSTDOC_CONFIG", "Rustdoc sourceBaseUrl must be an HTTP(S) URL without credentials.");
  }
  if (c.AgentDocs is { } agent && agent.MaxFullTextBytes is < 1024 or > 64 * 1024 * 1024)
   throw new DocForgeException("DOC_AGENT_CONFIG", "agentDocs.maxFullTextBytes must be between 1 KiB and 64 MiB.");
  if (c.Inventories is null || c.Inventories.Any(i=>i is null || new[] { i.Name,i.Path,i.Sha256,i.BaseUrl,i.Project,i.Version,i.Locale }.Any(string.IsNullOrWhiteSpace))) throw new DocForgeException("DOC_INVENTORY_CONFIG","Inventories require name, path, sha256, baseUrl, project, version and locale.");
  foreach (var i in c.Inventories) {
   if (i.Sha256.Length != 64 || !i.Sha256.All(Uri.IsHexDigit) || !Uri.TryCreate(i.BaseUrl,UriKind.Absolute,out var uri) || uri.Scheme is not ("https" or "http") || !string.IsNullOrEmpty(uri.UserInfo) || uri.Query.Length>0 || uri.Fragment.Length>0 || !i.BaseUrl.EndsWith('/')) throw new DocForgeException("DOC_INVENTORY_CONFIG","Inventory hashes must be SHA256 and base URLs must be HTTP(S) without credentials.");
  }
  if (c.Inventories.Select(i=>i.Name).Distinct(StringComparer.Ordinal).Count() != c.Inventories.Count) throw new DocForgeException("DOC_INVENTORY_CONFIG","Inventory names must be unique.");
  if (c.NavigationDepth is < 1 or > 6) throw new DocForgeException("DOC_NAV_DEPTH", "navigationDepth must be between 1 and 6.");
  if (c.Mode is not ("native" or "sphinx")) throw new DocForgeException("DOC_CONFIG_MODE", "mode must be native or sphinx.");
  if (c.Mode == "native")
  {
   if (c.Python.Enabled) throw new DocForgeException("DOC_CONFIG_MODE", "Native mode requires Python to be disabled.");
   if (document.DeclaredPythonKeys?.Any(k => k != "enabled") == true) throw new DocForgeException("DOC_CONFIG_APPLICABILITY", "Bridge-only Python settings are invalid in native mode.");
  }
  else
  {
   if (!c.Python.Enabled || string.IsNullOrWhiteSpace(c.Python.Executable) || string.IsNullOrWhiteSpace(c.Python.EnvironmentLock) || c.Python.TimeoutSeconds <= 0) throw new DocForgeException("DOC_CONFIG_BRIDGE", "Sphinx mode requires enabled Python, executable, environmentLock and a positive timeoutSeconds.");
   // Include roots declare captured inputs, not Sphinx rendering options (for example AutoAPI modules).
   string[] native = ["entry", "navigation", "basePath", "theme", "project", "version", "locale", "navigationDepth", "tags", "exclude", "inventories", "api", "requirements", "doxygen", "rustdoc", "agentDocs", "plugins", "publishing", "book", "components", "replacements"];
   string? supplied = native.FirstOrDefault(document.DeclaredKeys.Contains);
   if (supplied is not null) throw new DocForgeException("DOC_CONFIG_APPLICABILITY", $"{supplied} is owned by Sphinx configuration in bridge mode.");
  }
 }
}
