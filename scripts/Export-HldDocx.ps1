# Exports docs/HIGH_LEVEL_DESIGN.md to Word (.docx) when Pandoc is installed.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$input = Join-Path $root "docs\HIGH_LEVEL_DESIGN.md"
$output = Join-Path $root "docs\CommerceHub-HLD.docx"

$pandoc = @(
    "$env:ProgramFiles\Pandoc\pandoc.exe",
    "${env:ProgramFiles(x86)}\Pandoc\pandoc.exe",
    "pandoc"
) | Where-Object { Test-Path $_ -ErrorAction SilentlyContinue; if ($_ -eq "pandoc") { $null -ne (Get-Command pandoc -ErrorAction SilentlyContinue) } } | Select-Object -First 1

if (-not $pandoc) {
    Write-Error "Pandoc not found. Install from https://pandoc.org/installing.html then re-run."
}

& $pandoc $input -o $output
Write-Host "Wrote $output"