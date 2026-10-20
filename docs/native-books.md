# Native books

Configure a book title, ordered chapter paths, and optional printHtml/epub outputs. Book files appear in `_docforge/book`. Chapter order is explicit and independent of site navigation.

EPUB uses the shared Markdown AST. It retains headings, paragraphs, code, emphasis, links, local images, nested lists, authored ordered-list starts, blockquotes, thematic breaks, tables and addressable footnotes. XHTML uses the chapter locale through both HTML and XML language attributes. Footnote links and bodies declare EPUB reading-system semantics. Chapters embed a portable local stylesheet; code languages and authored link/image titles are retained. Remote images fall back to readable source links rather than implicit downloads. Markdown raw authored HTML is preserved as readable source. Native reST uses a parsed HTML fallback that retains glossary definitions, figures, semantic containers and visible tab alternatives. Scripts and unsupported elements become readable source; event handlers and styles are omitted. The converter performs no network loading or script execution.

EPUB archive timestamps and metadata dates are fixed for deterministic publication. Cross-chapter links are rewritten to chapter XHTML files. Links to omitted chapters must use an explicit published HTTP(S) URL; relative site links are rejected by EPUB preflight.

Print output uses the HTML frontend with chapter-specific anchors. A browser or separate print engine produces PDF. No PDF engine is bundled.

EPUB builds reject links to site pages omitted from `book.chapters` and local attachments that are not packaged. This check runs before publication and retains the previous site on failure (`DOC_EPUB_RESOURCE`). Include linked chapters or use explicit published HTTP(S) URLs for online resources. Selected chapter links retain query strings and fragments in the EPUB; external links still require connectivity.

Print books convert links to selected chapters into chapter-local fragments and discard URL queries for those in-book destinations. External network-path URLs (`//host/path`) are preserved in print HTML; EPUB requires explicit HTTP(S) destinations.
