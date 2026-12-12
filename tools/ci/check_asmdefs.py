#!/usr/bin/env python3
"""Assembly-definition boundary check for The Frontier.

Parses every .asmdef under the given roots (default: Assets/ and Packages/) and fails if the
module layering in ARCHITECTURE.md / workstream-coordination-plan.md section 3.1
is broken:

  * A module may reference Frontier.Core and Frontier.Contracts, never another
    module's Runtime (or Editor) assembly. Talk through contracts instead.
  * Frontier.Contracts references only Frontier.Core (plus Unity).
  * Frontier.Core references no other Frontier module.
  * Only Frontier.Game (the composition root) may reference other modules'
    Runtime assemblies.
  * Frontier.Fakes (and any Frontier.<Module>.Fakes) references only Core and
    Contracts; only Tests assemblies and Frontier.Game may reference fakes.
  * Editor assemblies: own module, Core, Contracts. Tests: own module, Core,
    Contracts, Fakes. Nothing references a Tests assembly; only Editor/Tests
    reference an Editor assembly.
  * No reference cycles, no references to unknown Frontier.* names, no duplicate names.
  * Test/Editor assemblies are set up the way the Unity Test Framework expects.

Naming convention (anything starting with "Frontier." must match it):

    Frontier.<Module>                 runtime (same as .Runtime)
    Frontier.<Module>.Runtime
    Frontier.<Module>.Editor
    Frontier.<Module>.Fakes
    Frontier.<Module>.Tests            EditMode tests (Editor-only platform)
    Frontier.<Module>.Tests.PlayMode   PlayMode tests
    Frontier.<Module>.Tests.EditMode / .Editor.Tests are also accepted

Output is kept short on purpose (one line per violation, a summary line).
Pass --report <file> to also write a JSON report.

Usage: python3 tools/ci/check_asmdefs.py [--root Assets --root Packages] [--report out.json]
Exit code: 0 clean, 1 violations, 2 usage / parse error.
"""
from __future__ import annotations

import argparse
import json
import os
import re
import sys
from dataclasses import dataclass, field

PREFIX = "Frontier"
CORE = "Core"
CONTRACTS = "Contracts"
COMPOSITION_ROOTS = {"Game"}
FAKES_MODULE = "Fakes"

RUNTIME, EDITOR, FAKES, TESTS_EDIT, TESTS_PLAY, TESTS_ANY = (
    "Runtime", "Editor", "Fakes", "Tests.EditMode", "Tests.PlayMode", "Tests")
TEST_KINDS = {TESTS_EDIT, TESTS_PLAY, TESTS_ANY}

NAME_RE = re.compile(
    r"^Frontier\.(?P<module>[A-Z][A-Za-z0-9]*)"
    r"(?:\.(?P<kind>Runtime|Editor|Fakes|Tests|Tests\.EditMode|Tests\.PlayMode|Editor\.Tests))?$")

TEST_RUNNER_REFS = {"UnityEngine.TestRunner", "UnityEditor.TestRunner"}


@dataclass
class Asm:
    name: str
    path: str
    refs: list[str]
    data: dict
    module: str | None = None
    kind: str | None = None
    resolved: list[str] = field(default_factory=list)

    @property
    def frontier(self) -> bool:
        return self.module is not None

    def label(self) -> str:
        return f"{self.name} ({self.path})"


def _strip_json_comments(text: str) -> str:
    # asmdef files are plain JSON, but tolerate // comments and a BOM.
    text = text.lstrip("﻿")
    return re.sub(r"^\s*//.*$", "", text, flags=re.MULTILINE)


def load_asmdefs(roots: list[str]) -> tuple[list[Asm], dict[str, str], list[str]]:
    asms: list[Asm] = []
    guid_to_name: dict[str, str] = {}
    errors: list[str] = []
    for root in roots:
        if not os.path.isdir(root):
            continue
        for dirpath, dirnames, filenames in os.walk(root):
            dirnames[:] = [d for d in dirnames if not d.startswith(".") and not d.endswith("~")]
            for fn in filenames:
                if not fn.endswith(".asmdef"):
                    continue
                p = os.path.join(dirpath, fn)
                rel = os.path.relpath(p)
                try:
                    with open(p, encoding="utf-8") as f:
                        data = json.loads(_strip_json_comments(f.read()))
                except (OSError, json.JSONDecodeError) as e:
                    errors.append(f"PARSE {rel}: {e}")
                    continue
                name = data.get("name")
                if not name:
                    errors.append(f"PARSE {rel}: missing \"name\"")
                    continue
                asm = Asm(name=name, path=rel, refs=list(data.get("references", [])), data=data)
                m = NAME_RE.match(name)
                if m:
                    asm.module = m.group("module")
                    kind = m.group("kind") or RUNTIME
                    asm.kind = TESTS_EDIT if kind in ("Editor.Tests", "Tests") else kind
                elif name == PREFIX or name.startswith(PREFIX + "."):
                    errors.append(f"NAMING {rel}: '{name}' does not match "
                                  "Frontier.<Module>[.Runtime|.Editor|.Fakes|.Tests[.EditMode|.PlayMode]]")
                asms.append(asm)
                meta = p + ".meta"
                if os.path.isfile(meta):
                    with open(meta, encoding="utf-8", errors="replace") as f:
                        gm = re.search(r"^guid:\s*([0-9a-fA-F]{32})", f.read(), re.MULTILINE)
                    if gm:
                        guid_to_name[gm.group(1).lower()] = name
    return asms, guid_to_name, errors


def classify_test(asm: Asm) -> str | None:
    """Return EditMode/PlayMode for any asmdef that is a test assembly."""
    d = asm.data
    is_test = (bool(TEST_RUNNER_REFS & set(asm.resolved))
               or "UNITY_INCLUDE_TESTS" in d.get("defineConstraints", [])
               or "nunit.framework.dll" in d.get("precompiledReferences", []))
    if not is_test:
        return None
    return "EditMode" if d.get("includePlatforms") == ["Editor"] else "PlayMode"


def is_fake(asm: Asm) -> bool:
    return asm.module == FAKES_MODULE or asm.kind == FAKES


def check_reference(src: Asm, dst: Asm) -> str | None:
    """Return a reason string if src -> dst breaks the layering, else None."""
    if not dst.frontier or not src.frontier:
        return None
    sm, sk, dm, dk = src.module, src.kind, dst.module, dst.kind
    src_test = sk in TEST_KINDS

    if dk in TEST_KINDS:
        return "nothing may reference a test assembly"
    if dk == EDITOR and sk != EDITOR and not src_test:
        return "only Editor and Tests assemblies may reference an Editor assembly"

    # Composition root may wire up anything (except tests/editor, handled above).
    if sm in COMPOSITION_ROOTS:
        return None
    if dm == sm:
        if sk == RUNTIME and dk == FAKES:
            return "runtime code must not depend on fakes"
        return None
    if sm == CORE:
        return "Frontier.Core must not reference other Frontier modules"
    if sm == CONTRACTS:
        return None if dm == CORE else "Frontier.Contracts may only reference Frontier.Core"
    if dm in (CORE, CONTRACTS):
        return None
    if is_fake(src) and not src_test:
        return "fakes may only reference Frontier.Core and Frontier.Contracts"
    if is_fake(dst):
        if src_test:
            return None
        return "only Tests assemblies (and the composition root) may reference fakes"
    return (f"module '{sm}' must not reference module '{dm}'; "
            "depend on Frontier.Contracts (use Frontier.Fakes in tests) instead")


def find_cycles(asms: list[Asm]) -> list[list[str]]:
    graph = {a.name: [r for r in a.resolved] for a in asms}
    names = set(graph)
    color: dict[str, int] = {}
    stack: list[str] = []
    cycles: list[list[str]] = []
    seen_keys: set[frozenset] = set()

    def dfs(n: str) -> None:
        color[n] = 1
        stack.append(n)
        for m in graph[n]:
            if m not in names:
                continue
            if color.get(m) == 1:
                cyc = stack[stack.index(m):] + [m]
                key = frozenset(cyc)
                if key not in seen_keys:
                    seen_keys.add(key)
                    cycles.append(cyc)
            elif color.get(m) is None:
                dfs(m)
        stack.pop()
        color[n] = 2

    sys.setrecursionlimit(max(1000, len(graph) * 4))
    for n in sorted(graph):
        if color.get(n) is None:
            dfs(n)
    return cycles


def check_setup(asm: Asm) -> list[str]:
    """Structural checks on Frontier test / editor assemblies."""
    out: list[str] = []
    d = asm.data
    if not asm.frontier:
        return out
    platforms = d.get("includePlatforms", [])
    refs = set(asm.resolved)
    if asm.kind in TEST_KINDS:
        if "UNITY_INCLUDE_TESTS" not in d.get("defineConstraints", []):
            out.append("test assembly needs defineConstraints [\"UNITY_INCLUDE_TESTS\"]")
        if "UnityEngine.TestRunner" not in refs:
            out.append("test assembly must reference UnityEngine.TestRunner")
        if not d.get("overrideReferences") or "nunit.framework.dll" not in d.get("precompiledReferences", []):
            out.append("test assembly needs overrideReferences true and precompiledReferences [\"nunit.framework.dll\"]")
        if d.get("autoReferenced", True):
            out.append("test assembly should set autoReferenced false")
        if asm.kind == TESTS_EDIT and platforms != ["Editor"]:
            out.append("EditMode test assembly must set includePlatforms [\"Editor\"]")
        if asm.kind == TESTS_EDIT and "UnityEditor.TestRunner" not in refs:
            out.append("EditMode test assembly must reference UnityEditor.TestRunner")
        if asm.kind == TESTS_PLAY and "Editor" in platforms:
            out.append("PlayMode test assembly must not be Editor-only (leave includePlatforms empty)")
        if asm.kind == TESTS_PLAY and "UnityEditor.TestRunner" in refs:
            out.append("PlayMode test assembly must not reference UnityEditor.TestRunner")
    elif asm.kind == EDITOR:
        if platforms != ["Editor"]:
            out.append("Editor assembly must set includePlatforms [\"Editor\"]")
    else:  # Runtime / Fakes
        if TEST_RUNNER_REFS & refs:
            out.append(f"{asm.kind} assembly must not reference the test runner")
        if platforms == ["Editor"]:
            out.append(f"{asm.kind} assembly must not be Editor-only")
    return out


def run(roots: list[str]) -> tuple[list[str], dict]:
    asms, guid_to_name, violations = load_asmdefs(roots)
    by_name: dict[str, Asm] = {}
    for a in asms:
        if a.name in by_name:
            violations.append(f"DUPLICATE '{a.name}': {by_name[a.name].path} and {a.path}")
        by_name[a.name] = a

    for a in asms:
        for r in a.refs:
            name = r
            if r.startswith("GUID:"):
                name = guid_to_name.get(r[5:].lower())
                if name is None:
                    # Package assemblies (Unity.Mathematics etc.) live in the package
                    # cache, which is not in git. Frontier asmdefs always commit their
                    # .meta, so an unknown GUID is a third-party assembly.
                    continue
            a.resolved.append(name)
            if name.startswith(PREFIX + ".") and name not in by_name:
                violations.append(f"UNRESOLVED {a.label()}: references unknown assembly '{name}'")

    for a in asms:
        for name in a.resolved:
            dst = by_name.get(name)
            if dst is None:
                continue
            why = check_reference(a, dst)
            if why:
                violations.append(f"LAYER {a.name} -> {dst.name}: {why} [{a.path}]")
        for problem in check_setup(a):
            violations.append(f"SETUP {a.name}: {problem} [{a.path}]")
        if a.frontier and a.kind not in TEST_KINDS and classify_test(a):
            violations.append(f"SETUP {a.name}: looks like a test assembly but is not named "
                              f"Frontier.<Module>.Tests[.EditMode|.PlayMode] [{a.path}]")

    for cyc in find_cycles(asms):
        violations.append("CYCLE " + " -> ".join(cyc))

    report = {
        "assemblies": {a.name: {"path": a.path, "module": a.module, "kind": a.kind,
                                "references": a.resolved} for a in asms},
        "violations": violations,
    }
    return violations, report


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--root", action="append", help="folder to scan (repeatable, default Assets and Packages)")
    ap.add_argument("--report", help="write a JSON report to this file")
    ap.add_argument("--max-lines", type=int, default=40, help="cap printed violations")
    args = ap.parse_args(argv)
    roots = args.root or ["Assets", "Packages"]
    if not any(os.path.isdir(r) for r in roots):
        print(f"asmdef-check: none of {roots} exist", file=sys.stderr)
        return 2

    violations, report = run(roots)
    if args.report:
        with open(args.report, "w", encoding="utf-8") as f:
            json.dump(report, f, indent=2)

    n = len(report["assemblies"])
    if not violations:
        print(f"asmdef-check: OK ({n} assemblies)")
        return 0
    for v in violations[: args.max_lines]:
        print(v)
    if len(violations) > args.max_lines:
        print(f"... {len(violations) - args.max_lines} more (see --report)")
    print(f"asmdef-check: FAILED, {len(violations)} violation(s) in {n} assemblies. "
          "Rules: docs/ci.md#assembly-boundaries")
    return 1


if __name__ == "__main__":
    sys.exit(main())
