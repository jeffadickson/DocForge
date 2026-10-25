# DocForge requirements workflow

The canonical tracker is [requirements/docforge.sdoc](../requirements/docforge.sdoc). It contains 30 preserved capability parents and 95 refinements derived from the developer manual. Each refinement has a StrictDoc Parent relation, milestone, source section, normative statement and verification criterion. Twenty narrow refinements previously passed the bound Windows/Linux acceptance ledger. They are currently reopened while the shared source scope changes; all 125 requirements are Proposed pending fresh acceptance evidence. The retained closure EVIDENCE fields point to requirements/closure-evidence.json. Other EVIDENCE links retain scoped implementation assignments and checkpoint associations in iterations/evidence.json; these are not blanket verification.

## Edit and regenerate

Edit the .sdoc file directly or through StrictDoc. Preserve UIDs when changing wording; allocate a new UID for a new behavior. Keep the original baseline snapshot in requirements/archive/baseline-r5.json as migration provenance. Generated register.md, requirements.json and requirements-traceability.md are views, not independent trackers.

From the repository root on Windows:

~~~text
dotnet run --project tools/DocForge.Build -- requirements --generate
dotnet run --project tools/DocForge.Build -- requirements
~~~

These C# commands run on Windows and Linux with the pinned .NET SDK. The local build graph runs the check without regenerating files. No Python is needed for validation or generated views.

The canonical source digest uses UTF-8 text with LF newlines, so Git's CRLF checkout conversion does not mark generated views stale. Verification source captures and newly generated evidence indexes still hash actual file bytes. The saved historical evidence index contains earlier capture digests that do not all match current checkout bytes; its semantic records are checked separately from newly computed digests. The frozen audit validates historical records against its pinned revision. Do not replace archived hashes with a claim that they were measured in a newer run.

The check command verifies unique UIDs, preserved baseline identities and behavior, existing parent requirements, valid manual section sources, normative statements, verification fields and current generated views. It intentionally supports this catalogue's field vocabulary. The official StrictDoc export independently validates SDoc syntax and resolves requirement relations.

Edit the canonical SDoc as text. An upstream StrictDoc export/editor remains an optional external integration, separate from the Python-free local build. The C# validator checks this project vocabulary and relationships; it does not claim to implement the full upstream StrictDoc grammar. No generated build directory belongs in source control.

## Status and evidence

The catalogue establishes traceability and test criteria. The implementation journal and checkpoint reports provide scoped evidence. Compare that evidence with every acceptance clause before changing a requirement to Verified. A baseline's milestone describes its first delivery; refinements in a later milestone do not silently become M1 release gates.

[The manual traceability map](requirements-traceability.md) identifies which sections supplied refinements. The map does not imply that every prose sentence is a requirement. Product naming, package/runtime versions, corpus choice, the bridge-lock schema and numerical performance budgets remain explicit design decisions.

## StrictDoc reference

The catalogue uses custom fields and Parent relations described in the [official StrictDoc user guide](https://strictdoc.readthedocs.io/en/stable/stable/docs/strictdoc_01_user_guide.html). Tool version 0.30.2 is pinned in requirements/strictdoc.txt. Transitive dependency versions are not locked by that single package pin.

## Evidence across development runs

Run `dotnet run --project tools/DocForge.Build -- evidence-index` to refresh the additive `iterations/evidence-index.json`. It preserves the original journals/checkpoints and scopes iteration numbers by run. Explicit requirement-to-case associations are retained where recorded; NUnit aggregate totals and product reviewer scores appear separately and do not imply requirement acceptance. Source report paths and hashes let readers verify which historical records were indexed. Indexed checkpoints are final saved reports; failed attempts and current-worktree verification artifacts remain separate under their original run/output directories. The canonical StrictDoc catalogue remains authoritative, including each requirement's status.

The index now exposes unmapped case names and each requirement's remaining acceptance text. Missing/invalid checkpoint provenance and mismatched checkpoint identities fail generation. Historical abbreviated source SHAs are preserved with explicit warnings rather than silently expanded or treated as full source identities. Independent verification also runs the evidence-index unit tests.

The [100-iteration build hardening record](../iterations/runs/build-hardening-20261020/README.md) adds scoped DOC-010/DOC-029 journal associations and retained controlled package evidence without changing canonical statuses. Each journal hash describes the actual authored intermediate step; later repairs are represented by commits and final input captures. Full, focused, platform and package scopes remain separate. Aggregate test totals and the artifact-integrity command do not establish every acceptance clause or authenticate a manifest.

## Bound requirement closure

The [closure ledger](../requirements/closure-evidence.json) binds exact normative and acceptance text, SHA-256 hashes, a full code commit, and dedicated named tests to actual full Windows and Ubuntu WSL receipts. The [100-iteration closure run](../iterations/runs/requirements-closure-20261020/README.md) records reviews, repairs, raw source digests, skip scopes and controlled package acceptance. All 40 selected cases passed exactly once on each platform before the 20 canonical transitions. Broader capability parents and release gates remain open.

Run `dotnet run --project tools/DocForge.Build -- requirements-closure` to check eligibility. The ordinary requirements check also validates every Verified row and requires its sole evidence reference to be the bound ledger claim. The additive evidence index mirrors that canonical state; aggregate test totals or generic journal associations cannot close clauses.

The ledger checks report/capture/TRX integrity, source parents, runtime OS, result totals, exact passing case names and scoped code input sets/hashes. It does not authenticate execution or independently establish that every graph job ran. Real graph logs and binary logs remain the execution record. Valid UTF-8 textual inputs permit whole-file LF/CRLF checkout variants; binary inputs remain exact. Actual Windows/Linux captures retain distinct raw digests. Validation assumes stable files during the check.

Changes anywhere in the ledger's shared code/runtime-fixture scope invalidate its existing source binding. Reopen all Verified claims sharing that ledger before verifying changed source, obtain a new clean committed candidate and full Windows/Linux receipts, re-review the exact clauses, update the ledger and reclose only supported claims. Do not weaken the guard, reuse stale captures or rewrite archived evidence. Documentation/evidence-only changes outside that code scope still receive metadata/link/integrity checks; their exact normative and acceptance text must continue to match.

For cross-platform closure receipts, use fresh checkouts with consistent whole-file LF or CRLF text. Git-clean status alone does not establish consistent working-tree newline bytes. Mixed-newline receipts can pass on their authoring checkout yet fail the documented whole-file policy on the other platform. Validate both requirements-closure and ordinary requirements on both runtime/checkouts before the final canonical transition. The active run retains the actual failure and replacement Windows receipt without rewriting either capture.

The full-manual migration closes only DOC-018 at code candidate 82dd61626d6aea4009dbbdec557e234f7dca5221, with fresh Windows and Ubuntu receipts and a final clause review. The ledger also validates the earlier twenty named-test bindings against these runs, but their canonical statuses remain Proposed; this task did not re-review their full clauses. One requirement is Verified and 124 remain Proposed.
