#!/usr/bin/env python3
"""Print a short summary of Unity Test Framework results (NUnit 3 XML).

Keeps CI output small: one line of totals plus the first few failures with the
first line of their message. Full details stay in the uploaded artifacts.

Usage: python3 tools/ci/summarize_tests.py <results dir or xml> [--summary FILE] [--max 10]
Exit code is always 0; the test step itself decides pass/fail.
"""
from __future__ import annotations

import argparse
import glob
import os
import sys
import xml.etree.ElementTree as ET


def collect(path: str) -> list[str]:
    if os.path.isfile(path):
        return [path]
    return sorted(glob.glob(os.path.join(path, "**", "*.xml"), recursive=True))


def summarize(files: list[str], limit: int) -> str:
    totals = {"total": 0, "passed": 0, "failed": 0, "skipped": 0}
    failures: list[str] = []
    for f in files:
        try:
            root = ET.parse(f).getroot()
        except ET.ParseError:
            continue
        if root.tag != "test-run":
            continue
        for k in ("total", "passed", "failed", "skipped"):
            totals[k] += int(root.get(k, "0") or 0)
        for case in root.iter("test-case"):
            if case.get("result") == "Failed":
                msg = case.findtext("failure/message") or ""
                first = msg.strip().splitlines()[0] if msg.strip() else ""
                failures.append(f"- `{case.get('fullname')}`: {first[:200]}")
    if not files or totals["total"] == 0 and not failures:
        return "No test results found (did Unity fail to start or compile? see the uploaded logs)."
    lines = [f"Tests: {totals['passed']} passed, {totals['failed']} failed, "
             f"{totals['skipped']} skipped, {totals['total']} total"]
    if failures:
        lines.append("First failures:")
        lines += failures[:limit]
        if len(failures) > limit:
            lines.append(f"- ... {len(failures) - limit} more in the artifacts")
    return "\n".join(lines)


def main(argv=None) -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("path")
    ap.add_argument("--summary")
    ap.add_argument("--max", type=int, default=10)
    args = ap.parse_args(argv)
    text = summarize(collect(args.path), args.max)
    print(text)
    if args.summary:
        with open(args.summary, "a", encoding="utf-8") as f:
            f.write(text + "\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
