#!/usr/bin/env python3
"""Write missing Unity .meta files under Assets/ with GUIDs derived from the path.

Why: Unity creates a random GUID for every new file the first time an editor
sees it. With many agents working in parallel (most without an editor), two
checkouts would invent different GUIDs for the same file and break references.
Deriving the GUID from the asset path makes every checkout agree.

Usage:
  python3 tools/gen_metas.py          # write missing metas, remove orphaned ones
  python3 tools/gen_metas.py --check  # exit 1 if any meta is missing, orphaned or a GUID is duplicated

Never change the GUID of an existing .meta: references in scenes and prefabs use it.
If you move a file, move its .meta with it (the GUID then no longer matches the
path, which is fine).
"""
import hashlib
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "Assets")

FOLDER = """fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
MONO = """fileFormatVersion: 2
guid: {guid}
MonoImporter:
  externalObjects: {{}}
  serializedVersion: 2
  defaultReferences: []
  executionOrder: 0
  icon: {{instanceID: 0}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
ASMDEF = """fileFormatVersion: 2
guid: {guid}
AssemblyDefinitionImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
TEXT = """fileFormatVersion: 2
guid: {guid}
TextScriptImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
NATIVE = """fileFormatVersion: 2
guid: {guid}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: {main}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
DEFAULT = """fileFormatVersion: 2
guid: {guid}
DefaultImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

TEXT_EXT = {".md", ".txt", ".json", ".xml", ".yaml", ".yml", ".csv", ".bytes", ".html"}
# Native assets: mainObjectFileID per type (ScriptableObject assets = 11400000).
NATIVE_EXT = {".asset": 11400000, ".mat": 2100000, ".anim": 7400000,
              ".controller": 9100000, ".physicMaterial": 13400000, ".mixer": 24100000}


def guid_for(rel_path: str) -> str:
    return hashlib.md5(("frontier:" + rel_path.replace(os.sep, "/")).encode("utf-8")).hexdigest()


def template_for(path: str) -> str:
    if os.path.isdir(path):
        return FOLDER
    ext = os.path.splitext(path)[1]
    if ext == ".cs":
        return MONO
    if ext in (".asmdef", ".asmref"):
        return ASMDEF
    if ext in TEXT_EXT:
        return TEXT
    if ext in NATIVE_EXT:
        return NATIVE.replace("{main}", str(NATIVE_EXT[ext]))
    if ext == ".unity":
        return DEFAULT
    return None  # textures, models, audio: let the editor create importer settings


def walk():
    for dirpath, dirnames, filenames in os.walk(ASSETS):
        dirnames[:] = [d for d in dirnames if not d.startswith(".") and not d.endswith("~")]
        for d in dirnames:
            yield os.path.join(dirpath, d)
        for f in filenames:
            if f.endswith(".meta") or f.startswith("."):
                continue
            yield os.path.join(dirpath, f)


def main(argv):
    check = "--check" in argv
    problems = []
    if not os.path.isdir(ASSETS):
        print("No Assets/ folder"); return 1
    # Missing metas
    for path in walk():
        meta = path + ".meta"
        if os.path.exists(meta):
            continue
        tpl = template_for(path)
        rel = os.path.relpath(path, ROOT)
        if tpl is None:
            problems.append(f"missing meta (open in Unity to create): {rel}")
            continue
        if check:
            problems.append(f"missing meta: {rel}")
        else:
            with open(meta, "w", newline="\n") as fh:
                fh.write(tpl.format(guid=guid_for(rel)))
            print(f"wrote {rel}.meta")
    # Orphaned metas and duplicate GUIDs
    seen = {}
    for dirpath, dirnames, filenames in os.walk(ASSETS):
        for f in filenames:
            if not f.endswith(".meta"):
                continue
            meta = os.path.join(dirpath, f)
            target = meta[:-5]
            rel = os.path.relpath(meta, ROOT)
            if not os.path.exists(target):
                if check:
                    problems.append(f"orphaned meta: {rel}")
                else:
                    os.remove(meta); print(f"removed orphaned {rel}")
                continue
            with open(meta, encoding="utf-8", errors="replace") as fh:
                for line in fh:
                    if line.startswith("guid:"):
                        g = line.split(":", 1)[1].strip()
                        if g in seen:
                            problems.append(f"duplicate guid {g}: {rel} and {seen[g]}")
                        seen[g] = rel
                        break
    for p in problems:
        print(p)
    if problems and check:
        print(f"{len(problems)} meta problem(s). Run: python3 tools/gen_metas.py")
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
