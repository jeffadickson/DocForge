# Package recovery

Install the chosen candidate package into an explicit tool directory using a local NuGet source. Keep authored projects outside that tool directory.

The scheduled package case verifies installation, native init/build, uninstall, and reinstall of the exact candidate version while preserving authored source bytes. It is recovery evidence for one version. Upgrade and rollback between distinct released versions remain a separate release acceptance gate; this development run does not fabricate a previous release.

Candidate runtime targets and evidence requirements are in tools/development/platforms.json. Linux support awaits its own workflow result. Package receipts include SHA256 and the source revision, and packages include dependency notices.
