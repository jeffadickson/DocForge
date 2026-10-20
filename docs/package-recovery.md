# Package recovery

Install the chosen candidate package into an explicit tool directory using a local NuGet source. Keep authored projects outside that tool directory.

The scheduled package case verifies installation, native init/build, uninstall, and reinstall of the exact candidate version while preserving authored source bytes. It is recovery evidence for one version. Upgrade and rollback between distinct released versions remain a separate release acceptance gate; this development run does not fabricate a previous release.

Candidate runtime targets and evidence requirements are in tools/development/platforms.json. Linux support awaits its own workflow result. Package receipts include SHA256 and the source revision, and packages include dependency notices.

### Abandoned staging directories

`docforge clean-staging --config docforge.json --diagnostics json` reports staging siblings without deleting them. Add `--apply` to remove eligible directories. Eligibility requires the exact output-stage GUID naming convention, a valid ownership marker, no filesystem links anywhere in the tree, and no writes within the last 24 hours. The command holds the normal output/cache writer leases and refuses to run while a publication recovery journal exists. It leaves young, unowned, linked or malformed candidates, the current publication, backups and authored files intact. This is an explicit maintenance action; builds do not automatically remove old stages.
