"""Create a release receipt from existing package artifacts; never builds or publishes."""
import argparse
import hashlib
import json
import platform
import subprocess
from pathlib import Path

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("packages", type=Path)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    packages = sorted(args.packages.glob("*.nupkg"))
    if not packages:
        raise SystemExit("No package artifacts supplied")
    receipt = {"schemaVersion": 1, "sourceCommit": subprocess.check_output(["git", "rev-parse", "HEAD"], text=True).strip(),
               "environment": platform.platform(), "packages": [{"name": p.name, "sha256": hashlib.sha256(p.read_bytes()).hexdigest(), "bytes": p.stat().st_size} for p in packages],
               "notices": "THIRD-PARTY-NOTICES.txt", "acceptance": "iterations/checkpoints/150.json",
               "scope": "Candidate artifacts; no release or cross-platform acceptance inferred."}
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(receipt, indent=2) + "\n", encoding="utf-8")
if __name__ == "__main__":
    main()
