# Package recovery

Install the chosen candidate package into an explicit tool directory using a local NuGet source. Keep authored projects outside that tool directory.

The scheduled package case verifies installation, native init/build, uninstall, and reinstall of the exact candidate version while preserving authored source bytes. It is recovery evidence for one version. The controlled candidate-pair procedure below separately exercises one declared A -> B -> A transition. Arbitrary released-version combinations require their own evidence; no previous release is fabricated.

Candidate runtime targets and evidence requirements are in tools/development/platforms.json. Windows and Ubuntu passed installed-package and controlled two-version acceptance in [run 39481193183](https://github.com/jeffadickson/DocForge/actions/runs/39481193183) at `13bcf73d597df7a0ce35dbb9237e050165673219`. Package receipts include SHA256 and the source revision, and packages include dependency notices.

### Abandoned staging directories

`docforge clean-staging --config docforge.json --diagnostics json` reports staging siblings without deleting them. Add `--apply` to remove eligible directories. Eligibility requires the exact output-stage GUID naming convention, a valid ownership marker, no filesystem links anywhere in the tree, and no writes within the last 24 hours. The command holds the normal output/cache writer leases and refuses to run while a publication recovery journal exists. It leaves young, unowned, linked or malformed candidates, the current publication, backups and authored files intact. This is an explicit maintenance action; builds do not automatically remove old stages.

## Controlled two-version candidate acceptance

The next development candidate is `0.1.0-dev.1`. Run `dotnet msbuild build.proj -t:PackagePair -m` from a clean committed checkout. The C# harness builds pinned `2c98fc8` as candidate A (`0.1.0-dev`) and current source as candidate B. It records package SHA-256 values, versions and source revisions, then verifies A install/build/preview, B tool upgrade/build/preview, and `--allow-downgrade` rollback to A.

Installations use an isolated NuGet cache and verify installed payload bytes against each captured package. Every stage checks authored file hashes, runtime/receipt versions, cold cache rebuilding across versions and warm reuse within a version. Preview is probed over HTTP and then terminated; this does not claim graceful-shutdown acceptance.

The declared compatibility scope is the initialized native schema-1 project for those exact development candidates. Owned publication output is replaced atomically. Render caches from another engine version are ignored and rebuilt. Authored configuration/content is not migrated or rewritten. No general promise is made for arbitrary releases, bridge environments or other schemas. These are distinct actual development versions, not a fabricated prior release or same-version reinstall.

CI exercises the pair on Windows and Linux and uploads package files plus the actual platform report from `build/release-pair`. Each platform records its own package hashes; separate builds do not certify that one identical artifact ran everywhere. Failed attempts retain their reports and are not acceptance evidence.
