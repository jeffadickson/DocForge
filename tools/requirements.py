"""Validate DocForge's StrictDoc catalogue and maintain its generated views.

The SDoc file is canonical. This reader deliberately accepts only this project's
small field vocabulary; StrictDoc itself remains the authoritative syntax and
relationship validator. Run the pinned StrictDoc export as well as this check.
"""
from __future__ import annotations

import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
CANONICAL = Path("requirements/docforge.sdoc")
FIELDS = {"UID", "STATUS", "TAGS", "TITLE", "MILESTONE", "SOURCE", "OWNER",
          "EVIDENCE", "STATEMENT", "VERIFICATION"}

def fail(message):
    raise ValueError(message)

def manual_headings(text):
    visible = re.sub(r"(?ms)^~~~[^\n]*\n.*?^~~~[ \t]*$", "", text)
    return re.findall(r"(?m)^## (.+)$", visible)

def slug(title):
    return re.sub(r"[^a-z0-9 -]", "", title.lower()).replace(" ", "-")

def read_catalogue(root):
    text = (root / CANONICAL).read_text(encoding="utf-8-sig").replace("\r\n", "\n")
    records = []
    for raw in re.split(r"(?m)^\[REQUIREMENT\]\n", text)[1:]:
        body = re.split(r"(?m)^\[\[", raw, maxsplit=1)[0].strip()
        before, marker, relation = body.partition("\nRELATIONS:\n")
        data = {}
        lines = before.splitlines()
        index = 0
        while index < len(lines):
            line = lines[index]
            index += 1
            if not line.strip():
                continue
            match = re.fullmatch(r"([A-Z_]+):\s*(.*)", line)
            if not match or match[1] not in FIELDS:
                fail(f"Unsupported catalogue line: {line}")
            key, value = match.groups()
            if key in data:
                fail(f"Duplicate field {key}")
            if value == ">>>":
                content = []
                while index < len(lines) and lines[index] != "<<<":
                    content.append(lines[index])
                    index += 1
                if index == len(lines):
                    fail(f"Unterminated field {key}")
                index += 1
                value = "\n".join(content)
            data[key] = value
        if set(data) != FIELDS or any(not value for value in data.values()):
            fail(f"Missing/empty fields in {data.get('UID', 'unknown')}")
        parent = None
        if marker:
            match = re.fullmatch(r"- TYPE: Parent\n  VALUE: (DOC-\d{3})", relation.strip())
            if not match:
                fail(f"Unsupported relations for {data['UID']}")
            parent = match[1]
        records.append(dict(
            id=data["UID"], parent=parent, milestone=data["MILESTONE"],
            title=data["TITLE"], requirement=data["STATEMENT"],
            acceptance=data["VERIFICATION"], status=data["STATUS"],
            owner=data["OWNER"], evidence=[] if data["EVIDENCE"] == "None" else [data["EVIDENCE"]],
            source=data["SOURCE"], kind="Refinement" if parent else "Baseline",
        ))
    return records

def validate(root, records):
    ids = [r["id"] for r in records]
    if not records or len(ids) != len(set(ids)):
        fail("Empty catalogue or duplicate requirement UID")
    baseline = json.loads((root / "requirements/archive/baseline-r5.json").read_text(encoding="utf-8-sig"))
    original = {r["id"]: r for r in baseline["requirements"]}
    by_id = {r["id"]: r for r in records}
    for uid, old in original.items():
        if uid not in by_id or by_id[uid]["parent"] is not None:
            fail(f"Missing/changed baseline identity {uid}")
        row = by_id[uid]
        expected = "DocForge shall " + old["requirement"][0].lower() + old["requirement"][1:]
        if row["requirement"] != expected or row["acceptance"] != old["acceptance"]:
            fail(f"Changed archived baseline behavior {uid}")
    manual = (root / "docs/developer-manual.md").read_text(encoding="utf-8-sig")
    headings = {slug(m) for m in manual_headings(manual)}
    statements = set()
    for row in records:
        uid = row["id"]
        if not re.fullmatch(r"DOC-\d{3}", uid) or row["milestone"] not in {"M1", "M2", "M3", "M4"}:
            fail(f"Invalid identity/milestone {uid}")
        if row["status"] not in {"Proposed", "Approved", "Implemented", "Verified"} or (row["status"] == "Verified" and not row["evidence"]):
            fail(f"Unverified design requirement incorrectly marked complete: {uid}")
        if not row["requirement"].startswith("DocForge shall ") or row["requirement"] in statements:
            fail(f"Missing normative statement or duplicate behavior: {uid}")
        statements.add(row["requirement"])
        parent = row["parent"]
        if parent:
            if parent not in original:
                fail(f"Missing or nonbaseline parent {parent} for {uid}")
            prefix = "docs/developer-manual.md#"
            if not row["source"].startswith(prefix) or row["source"][len(prefix):] not in headings:
                fail(f"Broken manual source for {uid}")
        elif uid not in original:
            fail(f"New baseline without provenance: {uid}")
    return manual

def generated_views(root, records, manual):
    digest = hashlib.sha256((root / CANONICAL).read_bytes()).hexdigest()
    counts = Counter(r["kind"] for r in records)
    data = dict(schemaVersion=2, project="DocForge", revision=6,
                canonicalSource=str(CANONICAL).replace("\\", "/"),
                canonicalSha256=digest, trackerStatus="Canonical StrictDoc catalogue",
                requirements=records)
    register = ["# DocForge requirements register", "",
                "Generated from [docforge.sdoc](docforge.sdoc). Edit the StrictDoc source, then run tools/requirements.py generate.",
                "", f"{len(records)} proposed requirements: {counts['Baseline']} preserved capability parents and {counts['Refinement']} manual-derived refinements.",
                "Requirements remain Proposed pending their full acceptance gates. Scoped implementation/checkpoint associations are linked through EVIDENCE; these do not establish blanket verification. Metadata checks and StrictDoc export do not verify product behavior.",
                "", "| UID | Parent | Milestone | Requirement | Verification |",
                "| --- | --- | --- | --- | --- |"]
    for r in records:
        values = [r["id"], r["parent"] or "", r["milestone"], r["requirement"], r["acceptance"]]
        register.append("| " + " | ".join(v.replace("|", "\\|").replace("\n", " ") for v in values) + " |")
    coverage = ["# Manual requirements traceability", "",
                "Generated from the canonical StrictDoc source. Sources identify the manual section used to derive each refinement.",
                "Section traceability does not establish that every sentence is normative or that any acceptance test has passed.",
                "", "| Manual section | Requirement UIDs |", "| --- | --- |"]
    policy = {
        "delivery-milestones": [r["id"] for r in records if r["kind"] == "Baseline"],
        "verification": ["DOC-010", "DOC-018", "DOC-026"],
    }
    for heading in manual_headings(manual):
        anchor = slug(heading)
        linked = [r["id"] for r in records if r["source"] == f"docs/developer-manual.md#{anchor}"]
        linked += policy.get(anchor, [])
        if not linked:
            fail(f"Manual section has no requirement mapping: {heading}")
        coverage.append(f"| [{heading}](developer-manual.md#{anchor}) | {', '.join(linked)} |")
    coverage += ["", "## Open design decisions", "",
                 "Package/runtime targets, parser versions, real-manual corpus, Python environment-lock schema/creation command and measured performance budgets still need engineering decisions. These are not presented as implemented capabilities.",
                 "", "The original DOC-001 through DOC-030 IDs and verification text are preserved in requirements/archive/baseline-r5.json. Refinements add detail without renumbering those parents."]
    return {
        Path("requirements/requirements.json"): json.dumps(data, indent=2, ensure_ascii=False) + "\n",
        Path("requirements/register.md"): "\n".join(register) + "\n",
        Path("docs/requirements-traceability.md"): "\n".join(coverage) + "\n",
    }

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=["generate", "check"])
    args = parser.parse_args()
    records = read_catalogue(ROOT)
    manual = validate(ROOT, records)
    views = generated_views(ROOT, records, manual)
    for path, content in views.items():
        if args.command == "generate":
            (ROOT / path).write_text(content, encoding="utf-8", newline="\n")
        elif not (ROOT / path).exists() or (ROOT / path).read_text(encoding="utf-8-sig") != content:
            fail(f"Generated view is stale: {path}; run tools/requirements.py generate")
    counts = Counter(r["kind"] for r in records)
    print(f"{args.command}: {len(records)} requirements ({counts['Baseline']} baseline + "
          f"{counts['Refinement']} refinements); IDs, parents, source anchors and generated views valid.")

if __name__ == "__main__":
    try:
        main()
    except (ValueError, OSError, json.JSONDecodeError) as error:
        print(f"requirements error: {error}", file=sys.stderr)
        sys.exit(1)
