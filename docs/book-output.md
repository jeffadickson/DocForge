# Book output

Book configuration is opt in: title, ordered chapters, printHtml, epub. Chapters use source page paths and must exist. Native site publication remains transactional with the requested book artifacts.

Print HTML at _docforge/book/print.html uses the resolved HTML, prefixes anchors by chapter and rewrites chapter links. Open it in a browser to print or save PDF. A bundled PDF renderer is not supplied.

EPUB 3 at _docforge/book/manual.epub is a deterministic text-first adapter. Headings, prose, code and a reference appendix are retained. Raw interactive HTML is displayed as source rather than executed. It does not claim visual equivalence or full table/admonition layout parity. Readers should use print HTML for richer layout. External rendering dependencies are not installed implicitly.
