# Documentation design review history

Five sequential AI developer review and revision rounds were completed. These were AI reviews using experienced developer perspectives, not reviews by human developers. Round 1, 3 and 2 used separate reviewer agents; the first and second agents returned for rounds 4 and 5. Each reviewer received the original files and cumulative applied amendments. Revisions 1–5 were applied to the working draft in memory between rounds, then saved as revision 5. No engine implementation or acceptance tests were evaluated.

## Round 1

Perspective: Senior .NET and build systems.

- Align reST model tests with M2.
- Stage dependency invalidation by feature availability.
- Separate M1 internal extension seam from M3 public API.
- Define stable symbols and route collisions.
- Add transactional output requirement.

Resolution: Applied DOC-003, DOC-007, DOC-020, DOC-027, DOC-028 and manual architecture/publication changes.

## Round 2

Perspective: Senior Python and Sphinx interoperability.

- Pin full bridge environment, not only Sphinx.
- Specify strict warning and failure translation.
- Terminate descendant processes and stage bridge output.
- Keep unknown assessment and native/bridge evidence distinct.

Resolution: Applied DOC-015 through DOC-018 and DOC-027; expanded bridge setup, lifecycle, and migration evidence sections.

## Round 3

Perspective: Senior build and release reliability.

- Serialize writers and detect changing inputs.
- Canonicalize filesystem roots and include boundaries.
- Lock external inputs and define offline refresh behavior.
- Verify distributed artifacts on clean environments.

Resolution: Added DOC-029 and DOC-030; strengthened DOC-010, DOC-014, DOC-022, DOC-026; added reliability and release manual sections.

## Round 4

Perspective: Senior documentation tooling and developer experience.

- Specify config discovery/defaults/precedence and safe init.
- Define copyable label/reference/image syntax.
- Specify navigation and preview contracts.
- Version diagnostic JSON and .NET reference syntax.

Resolution: Amended DOC-001/002/004/005/006/008/019; added exact proposed commands, configuration, author examples and diagnostics.

## Round 5

Perspective: Senior interoperability developer final contract review.

- Reject contradictory native/bridge mode and enable switches.
- Specify native-only/shared/bridge configuration applicability.
- Distinguish finite JSON results from preview event streams.
- Make two-page author recipe and identity defaults explicit.

Resolution: Updated DOC-008, DOC-011, DOC-015/016 and manual acceptance traceability; added bridge config table/example, preview events, and two-page content.

## Remaining engineering decisions

Select the real-manual corpus and its expected manifest; choose supported .NET/runtime targets, parser dependency versions and product/package names; finalize Python environment-lock schema and creation command. Verify all proposed behavior through implementation tests before marking requirements complete. External tracker import awaits identification of the existing tracker.
