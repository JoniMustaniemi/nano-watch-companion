# Creates a Desktop shortcut to Nano Watch (publish folder).
# Run once after publish, or when you move the repo.

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$exePath = Join-Path $repoRoot "publish\NanoWatch.exe"

if (-not (Test-Path $exePath)) {
    Write-Host "Publishing Nano Watch to publish\ ..."
    Push-Location $repoRoot
    dotnet publish src/NanoWatch.App/NanoWatch.App.csproj -c Release -r win-x64 --self-contained false -o publish
    Pop-Location
    if (-not (Test-Path $exePath)) {
        throw "Expected $exePath after publish."
    }
}

$desktop = [Environment]::GetFolderPath("Desktop")
$shortcutPath = Join-Path $desktop "Nano Watch.lnk"

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $exePath
$shortcut.WorkingDirectory = Split-Path $exePath -Parent
$shortcut.Description = "Nano Watch companion"
$shortcut.Save()

Write-Host "Shortcut created: $shortcutPath"
Write-Host "Target: $exePath"