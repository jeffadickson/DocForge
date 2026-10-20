# DocForge requirements workflow

The canonical tracker is [requirements/docforge.sdoc](../requirements/docforge.sdoc). It contains 30 preserved capability parents and 95 refinements derived from the developer manual. Each refinement has a StrictDoc Parent relation, milestone, source section, normative statement and verification criterion. All 125 remain Proposed pending their full acceptance gates. EVIDENCE links point to scoped implementation assignments and checkpoint associations in iterations/evidence.json; these are not blanket verification.

## Edit and regenerate

Edit the .sdoc file directly or through StrictDoc. Preserve UIDs when changing wording; allocate a new UID for a new behavior. Keep the original baseline snapshot in requirements/archive/baseline-r5.json as migration provenance. Generated register.md, requirements.json and requirements-traceability.md are views, not independent trackers.

From the repository root on Windows:

~~~powershell
python -m venv build/strictdoc-venv
./build/strictdoc-venv/Scripts/python.exe -m pip install -r requirements/strictdoc.txt
./build/strictdoc-venv/Scripts/python.exe tools/requirements.py generate
./build/strictdoc-venv/Scripts/python.exe tools/requirements.py check
./build/strictdoc-venv/Scripts/strictdoc.exe export requirements/docforge.sdoc --formats html --output-dir build/requirements-html
~~~

On Linux, use build/strictdoc-venv/bin/python and build/strictdoc-venv/bin/strictdoc. The generator uses only the Python standard library. StrictDoc is documentation tooling; native DocForge remains specified to run without Python.

The check command verifies unique UIDs, preserved baseline identities and behavior, existing parent requirements, valid manual section sources, normative statements, verification fields and current generated views. It intentionally supports this catalogue's field vocabulary. The official StrictDoc export independently validates SDoc syntax and resolves requirement relations.

For local editing, run the installed strictdoc executable with server requirements/docforge.sdoc. The static HTML export and virtual environment live under ignored build/. No generated build directory belongs in source control.

## Status and evidence

The catalogue establishes traceability and test criteria. The implementation journal and checkpoint reports provide scoped evidence. Compare that evidence with every acceptance clause before changing a requirement to Verified. A baseline's milestone describes its first delivery; refinements in a later milestone do not silently become M1 release gates.

[The manual traceability map](requirements-traceability.md) identifies which sections supplied refinements. The map does not imply that every prose sentence is a requirement. Product naming, package/runtime versions, corpus choice, the bridge-lock schema and numerical performance budgets remain explicit design decisions.

## StrictDoc reference

The catalogue uses custom fields and Parent relations described in the [official StrictDoc user guide](https://strictdoc.readthedocs.io/en/stable/stable/docs/strictdoc_01_user_guide.html). Tool version 0.30.2 is pinned in requirements/strictdoc.txt. Transitive dependency versions are not locked by that single package pin.

## Evidence across development runs

Run `python tools/development/evidence_index.py` to refresh the additive `iterations/evidence-index.json`. It preserves the original journals/checkpoints and scopes iteration numbers by run. Explicit requirement-to-case associations are retained where recorded; NUnit aggregate totals and product reviewer scores appear separately and do not imply requirement acceptance. Source report paths and hashes let readers verify which historical records were indexed. Indexed checkpoints are final saved reports; failed attempts and current-worktree verification artifacts remain separate under their original run/output directories. The canonical StrictDoc catalogue remains authoritative, including each requirement's status.

The index now exposes unmapped case names and each requirement's remaining acceptance text. Missing/invalid checkpoint provenance and mismatched checkpoint identities fail generation. Historical abbreviated source SHAs are preserved with explicit warnings rather than silently expanded or treated as full source identities. Independent verification also runs the evidence-index unit tests.
