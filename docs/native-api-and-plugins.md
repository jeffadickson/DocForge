# Native API and managed plugins

Configure api with explicit sources, references and output. Optional namespaces restrict namespace roots; defineConstants and languageVersion select the compiler input profile. maxSourceBytes defaults to 4 MiB per source. Reference assembly metadata is inspected without executing assemblies. excludeAttributes reads metadata names without constructing attributes.

ExpandInheritdoc is opt in. Overrides, explicit cref targets and unambiguous interface contracts can supply source documentation. Authored sections take precedence, method parameter names are remapped by position, cycles and unavailable contracts are diagnosed. XPath/path selection, automatic MSBuild evaluation, external XML include files and source generators remain unsupported.

ReferenceLinks maps canonical XML documentation IDs to explicit HTTP(S) targets when no local declaration exists. Safe see/seealso hrefs are retained. Structured API metadata is published under _docforge/api.json.

Managed plugins use IDocForgePlugin contract 1 as trusted caller code. Inputs must be explicitly configured and read through PluginContext.ReadDependency; incomplete dependency declarations disable reuse. Collectible contexts isolate lifecycle, not permissions.

Generated API output carries obsolete messages and error flags as metadata and visible notices. Parameter references, paragraphs and multiline XML code retain their meaning. Inheritdoc remaps generic type and indexer parameter names, and named inline sections select the corresponding inherited section.
