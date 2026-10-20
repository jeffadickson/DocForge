# DocForge developer manual

Draft design manual, revision 6.

This manual defines the target behavior of DocForge for technical manuals and API references. Native Markdown, a reST subset, an explicitly locked Sphinx bridge, Roslyn API extraction and limited publishing adapters now have implementations. Some interfaces below remain design targets: use [implementation status](implementation-status.md), [build instructions](building.md), and the CLI help for current behavior and limits. The requirement catalogue retains Proposed status until each full acceptance gate is satisfied.

## Build model

The engine reads configuration, discovers sources, parses documents, registers symbols, resolves references, applies transforms, and renders outputs. Parsing all symbols before resolving references allows links to later pages. Each stage records its dependencies and source locations.

Markdown, reStructuredText, and API metadata feed a common semantic document model. A node carries its kind, attributes, children, and source location. Symbols use project/version/locale/domain/kind/canonical-name keys and carry a target. Routes normalize separators and URL encoding once; routes that differ only by case are rejected for portable hosting. Duplicate explicit labels and generated anchor collisions produce diagnostics instead of order-dependent suffixes. Renderers consume resolved nodes rather than parsing source syntax again.

The implementation currently packages Core and Cli, with Markdown, reST, references, native HTML, Roslyn and bridge adapters in Core. Native mode has no Python or Node dependency. Markdig 1.4.1 is the Markdown parser; selecting it does not imply MyST compatibility.

## Proposed author workflow

The project name is DocForge and the proposed executable name is docforge. Package naming remains a release decision.

1. Initialize a documentation directory with docforge init.
2. Write docs/index.md and add pages to navigation.
3. Run docforge build --strict to generate the site.
4. Run docforge serve for local preview.
5. Publish the generated directory with a static host.

Create docforge.json in the project directory with this proposed configuration:

~~~json
{
  "schemaVersion": 1,
  "source": "docs",
  "output": "_site",
  "basePath": "/manual/",
  "entry": "index.md",
  "strict": true,
  "mode": "native",
  "navigation": [{"page": "index.md"}, {"page": "guide.md", "title": "Guide"}],
  "python": { "enabled": false }
}
~~~

Create these two source files before running build:

docs/index.md:

~~~markdown
# Example manual {#home}
[Read the installation guide](xref:std:label:installation)
~~~

docs/guide.md:

~~~markdown
# Installation {#installation}
Follow the setup steps for your package.
[Return home](xref:std:label:home)
~~~

The expected outputs are _site/index.html, _site/guide.html, and generated local search/theme assets beneath _site/. Serve maps /manual/ to that output directory. M1 uses project=local, version=current, locale=en unless explicitly configured; these values are identity namespaces and do not implement M4 version/locale routing. This example is the acceptance fixture for DOC-001, DOC-002, DOC-004, DOC-005, DOC-025 and DOC-028.

The configuration filename is docforge.json. Commands use --config when supplied, otherwise only ./docforge.json; no ancestor search occurs. The --config argument is relative to the working directory, and configuration paths are relative to the configuration file. Defaults are source=docs, output=_site, cache=.docforge/cache, basePath=/, entry=index.md, strict=false, mode=native, python.enabled=false, and navigation=[entry]. schemaVersion=1 is required. Unknown keys are configuration errors. CLI options override explicit configuration, which overrides defaults; environment variables do not override configuration. init refuses to overwrite existing files.

Proposed commands:

~~~text
docforge init
docforge build --config "My Manual/docforge.json" --strict
docforge build --config docforge.json --diagnostics json
docforge serve --config docforge.json --host 127.0.0.1 --port 8080
docforge --help
~~~

The navigation array defines sidebar and previous/next order. Titles default to page titles; explicit title overrides affect navigation only. Unlisted pages are built and searchable but omitted from previous/next. Missing navigation pages fail at the configuration location. Preview binds loopback by default, reports its URL, and fails clearly on a busy port. Rebuild errors remain visible while the previous successful site stays available.

Paths are relative to the configuration file. The output directory must not overlap the source directory. Configuration validation precedes execution. This schema and the commands need implementation before these instructions become runnable.

## Configuration applicability

| Setting | Native mode | Sphinx bridge mode |
| --- | --- | --- |
| schemaVersion, source, output, cache, strict | Engine validates and applies them. | Engine maps source, staging output, separate doctree cache, and strict policy to Sphinx. |
| mode and python.enabled | mode=native requires enabled=false. | mode=sphinx requires enabled=true and complete Python settings. |
| entry, navigation, basePath, theme, Markdown settings | Engine controls these settings. | Explicit use is a configuration error; Sphinx conf.py controls content, navigation, theme and deployment URLs. |
| project, version, locale | Set native identity namespaces; defaults local/current/en. | Sphinx configuration controls its project metadata. |
| python.executable, environmentLock, timeoutSeconds | Unused; explicit bridge-only settings are errors. | All three are required. Timeout must be positive. |

Validate after CLI overrides. Invalid mode/enabled combinations fail before Python launches. Native defaults are not injected into the bridge configuration. Bridge builds use Sphinx's deployment settings; html_baseurl is a canonical site URL and is not a substitute for rewriting every path under native basePath.

Windows bridge configuration (Sphinx 9.1.0):

~~~json
{
  "schemaVersion": 1,
  "mode": "sphinx",
  "source": "sphinx-docs",
  "output": "_site-sphinx",
  "cache": ".docforge/sphinx-cache",
  "strict": true,
  "python": {
    "enabled": true,
    "executable": ".venv/Scripts/python.exe",
    "environmentLock": "python-environment.lock.json",
    "timeoutSeconds": 300
  }
}
~~~
On Linux, use `.venv/bin/python`. The implemented environment lock records interpreter identity and the complete installed distribution set, including normalized names, exact versions, original wheel SHA-256 values and installed payload fingerprints. The bridge currently supports Sphinx 9.1.0. Prepare the virtual environment separately and obtain matching wheels for every installed distribution, including installer packages reported by `pip freeze --all`.

Save the configuration as `bridge.json`, then explicitly create or refresh its lock:

~~~text
docforge lock-python --config bridge.json --wheelhouse build/sphinx-wheels
docforge build --config bridge.json --diagnostics json
~~~

`lock-python` is the refresh action and requires the prepared wheelhouse. A normal build verifies the existing lock and installed RECORD payload hashes before importing project configuration; it does not install dependencies, create a missing lock, or refresh changed inputs. Executable and lock paths resolve relative to `bridge.json`; the wheelhouse argument resolves relative to the command's working directory. Keep the prepared environment and wheelhouse available for an intentional refresh. See [Python bridge](python-bridge.md) for execution permissions, timeouts, provenance, offline preparation and log redaction limits.

The adapter invokes the supplied interpreter directly with argument-list equivalents of python -m sphinx -b html, adding the pinned version's documented strict reference/warning options (including nitpicky reference checks), a separate doctree directory, the configured source, and a generated staging directory. Staging is an engine-owned sibling on the output filesystem and is never a user-selected arbitrary deletion target. All bridge path fields are resolved relative to the selected configuration file, including the executable when it is a relative path. A non-root hosting fixture must verify Sphinx-generated page links and theme assets under /manual/; the engine does not rewrite Sphinx HTML.

## Author content

Markdown support begins with CommonMark, fenced code, tables, and explicit labels. The compatibility matrix will distinguish CommonMark extensions from MyST and Sphinx syntax. Stable explicit labels are preferred for references that must survive heading edits.

The proposed label extension appends {#label} to a heading; this is engine syntax beyond CommonMark. Link destinations beginning xref: use domain:kind:canonical-name, splitting only the first two colons after xref:. Page and image paths are relative to the containing source file; a leading slash means the docset source root and is rendered under basePath. Standard Markdown backslash escaping applies; percent-encode reserved characters in link destinations once. Identifiers are case-sensitive and compared after Unicode NFC normalization.

~~~markdown
## Installation {#installation}
[Install](guide.md#installation)
[Installation](xref:std:label:installation)
![Architecture](images/architecture.png)
~~~

A duplicate explicit label emits DOC_LABEL_DUPLICATE; an unresolved semantic link emits DOC_REF_MISSING. These example codes are proposed stable identifiers.

A reference resolves within its project, version, locale, and domain. Missing targets are errors in strict mode. Ambiguous targets require qualification; the engine must not silently choose a different API overload or documentation version.

Includes retain their original file and line provenance. Include cycles fail with the dependency chain. Conditional content is evaluated before reference resolution, so excluded targets cannot accidentally satisfy visible references.

## Sphinx migration

Start with static assessment. Do not execute conf.py merely to inspect a project. The assessor inventories source files, roles, directives, domains, themes, and configured extension names where statically readable; dynamically computed configuration is reported as unknown. Each finding is supported, unsupported, or unknown and records inspected file coverage. Generated sources, unresolved includes, and extension-dependent content remain unknown without further evidence. Static assessment is advisory and cannot guarantee a build.

Migration has three separate outcomes: native support, explicit bridge execution, or unsupported input. The compatibility matrix records the exact pinned Sphinx version and fixture evidence for each supported feature. Source compatibility does not imply Python extension or theme compatibility.

The first migration fixture must be a real, legally reusable manual with pinned source and license. Compare the semantic checklist rather than demanding identical HTML bytes across different engines. The fixture includes executable configuration, an extension, and included or generated content. Compare a versioned expected manifest of pages, navigation, targets, references, includes, code blocks, images, and diagnostic outcomes, with explicit omissions. Record native and bridge outcomes separately; a successful bridge build cannot establish native compatibility.

## Optional Python bridge

The first bridge uses a subprocess to invoke a pinned Sphinx installation as a whole build. It does not execute arbitrary Sphinx extensions inside the C# document model. Native and bridge builds are separate execution modes.

Native mode never launches Python. A bridge build requires an explicit configuration choice, a configured executable, pinned environment requirements, and a separate output directory. Enabling it permits project conf.py, extensions, and autodoc to execute with the subprocess user's permissions. A subprocess is an integration boundary, not a security sandbox.

Environment setup is a separate action. A dependency lock covers Python version, Sphinx, Docutils, themes, and extensions. Verify the supplied interpreter and installed distributions before executing project configuration, recording the environment fingerprint. A supplied virtual environment is invoked directly, without shell activation; builds do not install dependencies.

The bridge maps strict policy to the pinned Sphinx version's documented warnings-as-errors behavior. Record raw subprocess exit status separately from the engine outcome. Launch failure, timeout, and cancellation have distinct outcomes. Lifecycle status is structured by the engine; parsing extension logs is best effort and must not invent source locations. Keep arbitrary extension output available.

Timeout or cancellation terminates the process tree, drains stdout and stderr without deadlock, and releases temporary resources. Bridge output is staged and published only after successful completion under the requested warning policy. Bridge doctrees and caches are separate from native caches.

The bridge passes arguments without shell interpolation, streams structured status separately from logs, applies a timeout, propagates cancellation, and reports failure with the exit code and a redacted log. Dependency installation is a separate setup action. A later interchange format for Python-produced semantic data is deferred until whole-build interoperability is proven.

## Incremental builds
The build manifest records source hashes, include edges, configuration, parser and plugin versions, renderer settings, and symbol dependencies. A change invalidates every affected consumer, including pages whose reference target changed.

Deleted sources remove their generated artifacts. Changing navigation, global settings, or inventories invalidates relevant outputs. Successful incremental output must match a clean build with identical inputs. Failed builds must not publish a partially updated site.

## Build reliability and filesystem boundaries

Serialize writers per canonical output and cache location. Lock contention fails with an actionable diagnostic; cancellation releases owned locks. An OS-owned lock should release after process death; stale staging directories are recovered only after verifying no active owner. Watch events are coalesced and a new generation supersedes pending work. Before publication, verify all input fingerprints still match the build generation; input changes fail the build and schedule a fresh preview generation.

Resolve symlinks and Windows junctions when validating roots. Source, output, and cache may not overlap. Includes outside the source root require explicit allowed roots; allowed external files become hashed dependencies. Generated routes must remain inside the managed output, use portable names, and never direct cleanup outside that boundary.

## External inputs and release installation

External inventories, vendored assets/themes, and future repository inputs have pinned identity, provenance, and content hashes. An explicit refresh operation creates or changes the input lock; ordinary builds only verify it. A populated cache permits offline builds; a cold offline build fails with the missing input's identity. Network fetches have bounded time and size limits. Cached inputs are verified before use.

The supported platform/runtime/architecture matrix and exact installation commands remain release decisions. Verify each actual package outside the source checkout on clean Windows and Linux targets, including initialization, build, preview, assets, search under a URL prefix, paths with spaces/Unicode, upgrade, and rollback. Native package tests run without Python or Node. Published release evidence includes package hashes, dependency notices, environment details, and CI results.

## Plugins and API documentation

M1 establishes an internal versioned extension seam with deterministic registration and lifecycle ordering. M3 stabilizes the public API and its compatibility rejection rules. C# plugins register directives, roles, domains, transforms, or builders through a versioned interface. Registration declares input dependencies and cache effects. Plugins that cannot describe their dependencies force a conservative rebuild.

.NET extraction should use Roslyn and XML documentation to produce the same symbol model as authored references. Stable IDs must distinguish overloads and generic arity. Use C# XML documentation IDs as canonical member names. For example, [Start](xref:dotnet:member:M:Example.Scheduler.Start(System.Int32)) selects exactly that method overload. Bare overload-group names are ambiguous and require a qualified member; missing XML comments produce DOC_API_COMMENT_MISSING warnings and a signature-only entry. strict mode promotes these warnings. Python autodoc remains in bridge mode unless a separately specified adapter is implemented.

## Output and diagnostics

HTML output supplies navigation, local search, stable anchors, and a theme with accessible defaults. Hosting below a path such as /manual/ must preserve links, assets, and search. Print and EPUB adapters must define fallback behavior for interactive content.

Exit codes are 0 for success, 1 for content/configuration failure, 2 for operational failure, and 130 for cancellation. JSON diagnostics carry code, severity, message, optional source span, and related locations. Human messages must point to a corrective action where one is known. With --diagnostics json, finite commands emit exactly one JSON result envelope on stdout; progress and subprocess logs go to stderr. The envelope carries schemaVersion=1, outcome, diagnostics, and optional bridge rawExitCode. Diagnostics sort by normalized relative source path, line, column, code, then message; source positions are one-based Unicode scalar coordinates, paths use /, and unavailable positions are omitted. strict promotes warnings to failure; errors always fail.

~~~json
{"schemaVersion":1,"outcome":"content-failure","diagnostics":[{"code":"DOC_REF_MISSING","severity":"error","message":"Unknown target: scheduler","source":{"path":"guide.md","line":12,"column":3}}]}
~~~

For serve --diagnostics json, stdout is newline-delimited JSON event envelopes with schemaVersion=1, sequence (monotonically increasing per process), type, and payload. Types are ready, rebuild-complete, rebuild-failed, and shutdown. ready includes the URL; rebuild events include generation and the result envelope. Logs remain on stderr. A requested cancellation after readiness emits shutdown with outcome=cancelled and exits 130; cancelled finite commands emit a cancelled result when graceful shutdown is possible. No event delivery is promised after forced termination. Test two successful rebuilds, a failed rebuild retaining prior output, malformed bridge logs, and cancellation while independently validating stdout and stderr.

## Delivery milestones

- M1 delivers a usable native Markdown CLI, HTML, search, preview, dependency tracking, diagnostics, theme, and packaging.
- M2 adds the supported reST/Sphinx subset, inventories, migration assessment, optional whole-build Python bridge, and a real-manual acceptance gate.
- M3 adds .NET API extraction and the public plugin contract.
- M4 adds versions, locales, multiple repositories, print/EPUB adapters, and richer content.

The canonical [StrictDoc tracker](../requirements/docforge.sdoc) contains DOC-001 through DOC-125: 30 capability parents and 95 manual-derived refinements. See the [manual traceability map](requirements-traceability.md) and [requirements workflow](requirements-workflow.md). No requirement is marked implemented until linked test evidence passes.

## Verification

Maintain parser fixtures, symbol-resolution tests, clean-versus-incremental comparisons, bridge integration tests, and end-to-end manual builds. Pin reference-engine versions and fixture revisions. Test Windows and Linux, path prefixes, Unicode paths, output cleanup, and strict diagnostics.
A release needs an explicit supported-feature matrix, dependency notices, install and rollback instructions, and recorded acceptance evidence. Performance targets will be set after measuring an agreed corpus on documented hardware; no speed claim is made before measurement.

### Theme IDs and authored anchors

Authored anchor IDs remain stable. Generated search and main controls choose unused IDs. Custom theme shell IDs that collide with content are renamed together with their HTML ID references (including skip links and ARIA relationships). CSS selectors and arbitrary JavaScript strings are not rewritten: use `{{mainId}}` for a new theme's main ID and template HTML references, and style through classes or element selectors (external CSS is not templated), and avoid hardcoded content IDs in theme scripts. Keep `{{publicationHead}}` inside `<head>` and markup tokens in element content.
