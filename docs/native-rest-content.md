# Native reStructuredText content

Includes accept UTF-8 and resolve only within captured source or explicit include roots. Include cycles and chains longer than 64 files fail. Inline literal and fenced examples never trigger includes.

`include` supports zero-based `start-line` (inclusive), `end-line` (exclusive), negative indices, then `start-after` and `end-before` text markers. Source line and column offsets follow selected text. The `literal` flag or `code` language prevents recursive parsing.

`literalinclude` supports language, caption, one-based lines/ranges, whole-line start-at/start-after/end-at/end-before markers, dedent, prepend, append and UTF-8 encoding. Markers run before line selection, then dedent and affixes. Unsupported options fail explicitly. Line-number rendering and Python object selection still require bridge mode.

Narrative support includes comments, transitions, rubrics, compound/container blocks and versionadded/versionchanged/deprecated notices. Standard emphasis, strong, literal, code, title-reference and abbreviation roles work; code spans preserve their content.

See the copyable `examples/include-selection` project. Native reST remains a subset; this document does not claim complete Docutils or Sphinx compatibility.

Named hyperlink definitions support simple and phrase references, case and whitespace normalization, and explicit aliases with cycle diagnostics. Missing names are content diagnostics. HTTP(S) image substitutions support alt text and optional HTTP(S) link targets. Local image substitutions remain outside this native subset.

`tabs`/`tab` aliases render as static readable alternatives. Authored `confval` directives and roles publish standard-domain symbols; executable `conf.py` object registrations are still not imported.

Index entries support explicit single entries, comma shorthand, pair reversal and triple rotation. The native general index displays flattened term labels; grouped Sphinx index layout and runtime-generated entries remain outside this subset. Relative named hyperlink definitions retain their definition directory when expanded from includes.
