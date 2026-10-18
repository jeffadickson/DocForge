# DocForge

DocForge is a native C# documentation engine with an optional, explicitly locked whole-build Python/Sphinx bridge.

- [Build and package the native CLI](docs/building.md)
- [Canonical StrictDoc requirements](requirements/docforge.sdoc)
- [Generated requirements register](requirements/register.md)
- [Structured requirements view](requirements/requirements.json)
- [Developer manual](docs/developer-manual.md)
- [Manual requirements traceability](docs/requirements-traceability.md)
- [Requirements editing and validation](docs/requirements-workflow.md)
- [Documentation builder survey sources](docs/documentation-builder-sources.md)
- [Five design review rounds](docs/review-history.md)

The tracker contains 125 requirements: 30 capability parents and 95 manual-derived refinements. UIDs remain stable. Requirement assignments in the development journal do not by themselves establish acceptance.

The implementation run completed 150 passes with two requirement assignments per pass and tests at checkpoints 50, 100 and 150. See [implementation scope and remaining gates](docs/implementation-status.md), [checkpoint evidence](iterations/checkpoints/150.json), and [the iteration journal](iterations/journal.jsonl). Fixture evidence does not imply full Sphinx compatibility or verification of every requirement.
