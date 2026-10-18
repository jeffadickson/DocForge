# Native API and managed plugins

Configure api with explicit sources, references, and output (default api/reference.md). Paths are relative to the selected configuration. Roslyn 5.9.0 reads captured inputs without executing project assemblies, MSBuild or source generators. Public/protected declarations use XML documentation IDs in xref:dotnet:member: destinations. A missing XML comment yields DOC_API_COMMENT_MISSING, promoted by strict mode. Inheritdoc expansion remains unsupported and diagnosed.

Managed plugins implement IDocForgePlugin contract 1 in an explicitly configured assembly/type. They execute as trusted caller code. Collectible assembly contexts support lifecycle isolation, not a security boundary. Inputs must be declared in configuration and read through PluginContext.ReadDependency. CompleteDependencies=false disables render cache reuse. Transitive plugin assembly dependencies currently need packaging into the configured assembly; arbitrary assembly probing is not performed.

Run capabilities --diagnostics json for machine readable implementation limits. Bridge and native evidence remain separate.
