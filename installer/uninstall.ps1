# Orbit - uninstaller. Removes the app, the shortcuts and the Add/remove-programs
# entry. Your accounts and settings (in %AppData%\Orbit) are kept unless you say otherwise.

$ErrorActionPreference = 'SilentlyContinue'
$dest = Join-Path $env:LOCALAPPDATA 'Programs\Orbit'

Write-Host ''
Write-Host '  Uninstalling Orbit...' -ForegroundColor Cyan

# shortcuts
Remove-Item (Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\Orbit.lnk') -Force
Remove-Item (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Orbit.lnk') -Force
# startup entry (if "Start with Windows" was on)
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'Orbit' -ErrorAction SilentlyContinue
# add/remove-programs entry
Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Orbit' -Recurse -Force

$ans = Read-Host '  Also delete your saved accounts and settings? (y/N)'
if ($ans -match '^[Yy]') {
    Remove-Item (Join-Path $env:APPDATA 'Orbit') -Recurse -Force
    Write-Host '  Accounts and settings deleted.'
} else {
    Write-Host '  Accounts and settings kept in %AppData%\Orbit.'
}

# the program files (do this last; the folder holds this script)
Start-Process powershell -ArgumentList "-NoProfile -WindowStyle Hidden -Command `"Start-Sleep 1; Remove-Item -Recurse -Force '$dest'`""
Write-Host '  Done.' -ForegroundColor Green
Start-Sleep 2
