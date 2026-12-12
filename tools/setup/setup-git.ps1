# One-time setup per clone on Windows (PowerShell):
#   - installs Git LFS hooks
#   - registers UnityYAMLMerge as the merge driver named in .gitattributes
# Usage:  powershell -ExecutionPolicy Bypass -File tools\setup\setup-git.ps1 [-YamlMerge "C:\path\UnityYAMLMerge.exe"]
param([string]$YamlMerge = "")
$ErrorActionPreference = "Stop"
Set-Location (git rev-parse --show-toplevel)
git lfs install --local

if (-not $YamlMerge) {
    $version = (Select-String -Path "ProjectSettings\ProjectVersion.txt" -Pattern "^m_EditorVersion: (.+)$").Matches[0].Groups[1].Value
    $candidate = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Data\Tools\UnityYAMLMerge.exe"
    if (Test-Path $candidate) { $YamlMerge = $candidate }
}

if (-not $YamlMerge) {
    Write-Host "UnityYAMLMerge not found. Install Unity $version via Unity Hub, or pass -YamlMerge <path>."
    exit 0
}

$p = $YamlMerge -replace '\\', '/'
git config --local merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config --local merge.unityyamlmerge.driver "'$p' merge -h -p --force %O %B %A %A"
git config --local merge.unityyamlmerge.recursive binary
git config --local mergetool.unityyamlmerge.trustExitCode false
git config --local mergetool.unityyamlmerge.cmd "'$p' merge -p `"`$BASE`" `"`$REMOTE`" `"`$LOCAL`" `"`$MERGED`""
Write-Host "Configured UnityYAMLMerge: $YamlMerge"
