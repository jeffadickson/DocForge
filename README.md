# DocForge

DocForge is a native C# documentation engine with an optional whole-build Python/Sphinx bridge under development.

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

The active implementation run targets 150 local passes, two requirements per pass, with tests only at passes 50, 100 and 150. The final push follows the last checkpoint. See iterations/progress.json and iterations/journal.jsonl for durable progress.
