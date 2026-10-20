# Native books

Configure a book title, ordered chapter paths, and optional printHtml/epub outputs. Book files appear in `_docforge/book`. Chapter order is explicit and independent of site navigation.

EPUB uses the shared Markdown AST. It retains headings, paragraphs, code, emphasis, links, local images, nested lists, authored ordered-list starts, blockquotes, thematic breaks, tables and addressable footnotes. XHTML uses the chapter locale. Raw authored HTML is preserved as readable source rather than executed inside the book.

EPUB archive timestamps and metadata dates are fixed for deterministic publication. Cross-chapter links are rewritten to chapter XHTML files. Chapters omitted from the book can still have site links; these do not imply complete offline availability.

Print output uses the HTML frontend with chapter-specific anchors. A browser or separate print engine produces PDF. No PDF engine is bundled.
