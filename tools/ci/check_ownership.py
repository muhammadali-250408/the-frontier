#!/usr/bin/env python3
"""Ownership report for a branch or PR, driven by docs/ownership.yml.

Lists which workstreams the changed files belong to, which files touch
protected paths (need integrator review, e.g. Contracts, ADRs, ProjectSettings),
and which files no workstream owns. Report-only by default (exit 0); pass
--strict to exit 1 when protected or unowned paths are touched.

ownership.yml shape:
    workstreams:
      "1.2": {name: ..., owner_thread: ..., paths: [Assets/Frontier/Core/, ...], contract_page: ...}
    shared: [docs/STATUS.md, ...]
    protected: [Assets/Frontier/Contracts/, docs/adr/, ProjectSettings/, Packages/manifest.json]

Paths are prefixes, or globs using * (within a folder) and ** (any depth).

Usage: python3 tools/ci/check_ownership.py [--base origin/main] [--files a b ...]
       [--ownership docs/ownership.yml] [--strict] [--summary $GITHUB_STEP_SUMMARY]
"""
from __future__ import annotations

import argparse
import re
import subprocess
import sys

try:
    import yaml  # PyYAML
except ImportError:  # pragma: no cover
    yaml = None


def pattern_to_regex(pat: str) -> re.Pattern:
    pat = pat.strip().lstrip("./")
    if not any(c in pat for c in "*?["):
        return re.compile(re.escape(pat) + ("" if pat.endswith("/") else r"(?:/|$)"))
    out, i = "", 0
    while i < len(pat):
        if pat.startswith("**/", i):
            out += r"(?:.*/)?"; i += 3
        elif pat.startswith("**", i):
            out += r".*"; i += 2
        elif pat[i] == "*":
            out += r"[^/]*"; i += 1
        elif pat[i] == "?":
            out += r"[^/]"; i += 1
        else:
            out += re.escape(pat[i]); i += 1
    return re.compile(out + r"(?:/|$)")


def matches(path: str, pats: list[str]) -> bool:
    return any(pattern_to_regex(p).match(path) for p in pats or [])


def changed_files(base: str) -> list[str]:
    res = subprocess.run(["git", "diff", "--name-only", f"{base}...HEAD"],
                         capture_output=True, text=True, check=True)
    return [l for l in res.stdout.splitlines() if l]


def analyse(files: list[str], cfg: dict) -> dict:
    ws = cfg.get("workstreams") or {}
    touched: dict[str, list[str]] = {}
    protected, unowned = [], []
    for f in files:
        owners = [wid for wid, w in ws.items() if matches(f, (w or {}).get("paths", []))]
        for o in owners:
            touched.setdefault(str(o), []).append(f)
        if matches(f, cfg.get("protected", [])):
            protected.append(f)
        if not owners and not matches(f, cfg.get("shared", [])) and f not in protected:
            unowned.append(f)
    return {"touched": touched, "protected": protected, "unowned": unowned}


def render(result: dict, cfg: dict) -> str:
    ws = cfg.get("workstreams") or {}
    lines = []
    t = result["touched"]
    if t:
        lines.append("Workstreams touched: " + ", ".join(
            f"{k} {(ws.get(k) or ws.get(_num(k)) or {}).get('name', '')} ({len(v)} files)".replace("  ", " ")
            for k, v in sorted(t.items())))
    if len(t) > 1:
        lines.append(f"Note: this change spans {len(t)} workstreams; check that is intended.")
    if result["protected"]:
        lines.append(f"Needs integrator review, protected paths ({len(result['protected'])}): "
                     + ", ".join(result["protected"][:10]))
    if result["unowned"]:
        lines.append(f"Not in ownership.yml ({len(result['unowned'])}): " + ", ".join(result["unowned"][:10]))
    return "\n".join(lines) or "No owned paths touched."


def _num(k):
    try:
        return float(k)
    except ValueError:
        return k


def main(argv=None) -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--ownership", default="docs/ownership.yml")
    ap.add_argument("--base", default="origin/main")
    ap.add_argument("--files", nargs="*")
    ap.add_argument("--strict", action="store_true")
    ap.add_argument("--summary", help="append a Markdown summary to this file")
    args = ap.parse_args(argv)
    if yaml is None:
        print("ownership-check: PyYAML missing (pip install pyyaml)", file=sys.stderr)
        return 2
    try:
        with open(args.ownership, encoding="utf-8") as f:
            cfg = yaml.safe_load(f) or {}
    except FileNotFoundError:
        print(f"ownership-check: {args.ownership} not found, skipping")
        return 0
    cfg["workstreams"] = {str(k): v for k, v in (cfg.get("workstreams") or {}).items()}
    files = args.files if args.files is not None else changed_files(args.base)
    result = analyse(files, cfg)
    text = render(result, cfg)
    print(text)
    if args.summary:
        with open(args.summary, "a", encoding="utf-8") as f:
            f.write("### Ownership\n\n" + text.replace("\n", "\n\n") + "\n")
    if args.strict and (result["protected"] or result["unowned"]):
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
