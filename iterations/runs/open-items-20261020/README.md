# Open-item implementation batch — 2026-10-20

Baseline: `cbaed6676a88f4973871b868f10776a8d2aad83a`.

Implemented follow-ups from #20:

- Explicit `clean-staging` report command; `--apply` only deletes owned GUID-named, link-free staging siblings with no writes for 24 hours. Normal output/cache leases protect active builds; any publication journal blocks cleanup. Tests preserve current output, unowned/young/malformed candidates and junction targets.
- Plugin-constructor cancellation propagates through reflection to the normal cancelled outcome/exit 130, with failed contexts disposed and writer leases released.
- A composed acceptance journey covers imported reST navigation, native C# API references, a custom theme, non-root deployment, images, print/EPUB, pinned-input refresh, incremental/clean parity and previous-output preservation on failure.

Release/evidence work:

- Actual GitHub run [39472579821](https://github.com/jeffadickson/DocForge/actions/runs/39472579821) passed Windows but failed four Linux EPUB image cases. Site-root image URLs were misclassified as absolute filesystem URIs on Unix; bundling now uses explicit site-path/network-path rules. Existing image regressions and the composed journey cover this behavior.
- The evidence index exposes unmapped cases and pending acceptance clauses, rejects invalid/missing provenance and mismatched checkpoint identities, and explicitly warns about abbreviated legacy SHAs and historical build-only reports without platforms. No platform or full commit identity is invented.
- The historical audit pins the completed evolution revision `c69ad6d532defccb58d4486ceb955e002897a57d` rather than comparing its source snapshot with ongoing development. It checks current historical records against the pinned committed bytes. Temporary Git fixtures prove corruption rejection and independence from later HEAD changes.
- CI fetches history and runs the frozen audit separately from independent current-source verification. Eight Python evidence-tool tests run during verification.

Local verification:

- Full native Release suite: **469 passed, 0 failed, 4 skipped**, line coverage **96.6% (1800/1862)**, branch coverage **80.2% (2421/3015)**. Two skips are historical evolution-only guards; two require unavailable Windows symbolic-link privileges. The new cleanup test exercises an actual Windows junction without skipping.
- Final tooling changes: **8 Python tests passed**, actual frozen audit passed, real-source evidence-index regeneration succeeded.
- Final focused verification: **13 passed, 0 failed, 0 skipped**, with source capture unchanged. Native source and NUnit test bytes match the preceding full run; only evidence tools/workflow changed afterward.

[Full local report](full/verification.json), [full TRX](full/results.trx), [full coverage](full/Summary.json), [final focused report](focused/verification.json), and [focused source hashes](focused/inputs.json) retain local evidence. Remote final-platform outcomes are tracked in [#20](https://github.com/jeffadickson/DocForge/issues/20) and #15 after this commit triggers CI; they are not preclaimed here.

No previous run journals/checkpoints or canonical requirement statuses were changed. The two-version package acceptance gate (#17), browser/EPUB reader acceptance, and the larger capability roadmap remain separate work.
