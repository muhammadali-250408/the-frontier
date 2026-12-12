#!/usr/bin/env bash
# One-time setup per clone (macOS / Linux / Git Bash on Windows):
#   - installs Git LFS hooks
#   - registers UnityYAMLMerge as the merge driver named in .gitattributes
# Usage: tools/setup/setup-git.sh [path-to-UnityYAMLMerge]
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
git lfs install --local

YAML_MERGE="${1:-}"
if [ -z "$YAML_MERGE" ]; then
  VERSION=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
  for c in \
    "/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/Helpers/UnityYAMLMerge" \
    "$HOME/Unity/Hub/Editor/$VERSION/Editor/Data/Tools/UnityYAMLMerge" \
    "/c/Program Files/Unity/Hub/Editor/$VERSION/Editor/Data/Tools/UnityYAMLMerge.exe"; do
    if [ -x "$c" ] || [ -f "$c" ]; then YAML_MERGE="$c"; break; fi
  done
fi

if [ -z "$YAML_MERGE" ]; then
  echo "UnityYAMLMerge not found (no Unity editor on this machine?)."
  echo "Merges of scenes/prefabs will fall back to Git's text merge. Pass the path as an argument to fix."
  git config --local merge.unityyamlmerge.name "Unity SmartMerge (not installed, text fallback)"
  git config --local merge.unityyamlmerge.driver "false"
  exit 0
fi

git config --local merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config --local merge.unityyamlmerge.driver "'$YAML_MERGE' merge -h -p --force %O %B %A %A"
git config --local merge.unityyamlmerge.recursive binary
git config --local mergetool.unityyamlmerge.trustExitCode false
git config --local mergetool.unityyamlmerge.cmd "'$YAML_MERGE' merge -p \"\$BASE\" \"\$REMOTE\" \"\$LOCAL\" \"\$MERGED\""
echo "Configured UnityYAMLMerge: $YAML_MERGE"
