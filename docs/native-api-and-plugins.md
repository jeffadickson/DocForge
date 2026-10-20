# Native API and managed plugins

Configure api with explicit sources, references and output. Optional namespaces restrict namespace roots; defineConstants and languageVersion select the compiler input profile. maxSourceBytes defaults to 4 MiB per source. Reference assembly metadata is inspected without executing assemblies. excludeAttributes reads metadata names without constructing attributes.

ExpandInheritdoc is opt in. Overrides, explicit cref targets and unambiguous interface contracts can supply source documentation. Authored sections take precedence, method parameter names are remapped by position, cycles and unavailable contracts are diagnosed. XPath/path selection, automatic MSBuild evaluation, external XML include files and source generators remain unsupported.

ReferenceLinks maps canonical XML documentation IDs to explicit HTTP(S) targets when no local declaration exists. Safe see/seealso hrefs are retained. Structured API metadata is published under _docforge/api.json.

Exact `xref:dotnet:member:` XML IDs take precedence over shorthand overload groups. A parameterless method uses its canonical ID without parentheses, for example `M:Sample.C.Run`. Select a group explicitly with `xref:dotnet:overload:M:Sample.C.Run`; a group with several candidates requires qualification. Existing shorthand member references only fall back to groups when no exact declaration exists.

Managed plugins use IDocForgePlugin contract 1 as trusted caller code. Inputs must be explicitly configured and read through PluginContext.ReadDependency; incomplete dependency declarations disable reuse. Collectible contexts isolate lifecycle, not permissions.

Generated API output carries obsolete messages and error flags as metadata and visible notices. Parameter references, paragraphs and multiline XML code retain their meaning. Inheritdoc remaps generic type and indexer parameter names, and named inline sections select the corresponding inherited section.

Plugin-private managed helper assemblies may be declared as `.dll` entries in the plugin's `inputs` array. The loader reads their assembly metadata and bytes from the captured input snapshot, resolves exact requested identities, and rejects duplicate simple names. It does not probe neighboring files for undeclared helpers. Declared helper changes invalidate page reuse. Framework/default-context resolution still follows .NET rules; collectible contexts are a lifecycle mechanism, not a dependency or permission sandbox. Native libraries and automatic NuGet/deps.json probing are unsupported.

Plugin constructors, metadata getters and transforms may signal cancellation with `OperationCanceledException`. Constructor cancellation wrapped by reflection is unwrapped and propagates to the normal cancelled outcome (CLI exit 130); it is not reported as a plugin load failure. Failed loads dispose their collectible contexts and release the build lease.
