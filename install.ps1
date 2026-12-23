# Builds ClaudeCall.exe, puts "Claude Call" on the desktop and starts it.
# Run it again after changing the code.
$ErrorActionPreference = 'Stop'

$exe = "$PSScriptRoot\ClaudeCall.exe"
$running = Get-Process ClaudeCall -ErrorAction SilentlyContinue
if ($running) { $running | Stop-Process; $running | Wait-Process -Timeout 5 }

& "$PSScriptRoot\build.ps1"

$path = "$([Environment]::GetFolderPath('Desktop'))\Claude Call.lnk"
$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($path)
$shortcut.TargetPath = $exe
$shortcut.Arguments = ''
$shortcut.WorkingDirectory = $PSScriptRoot
$shortcut.IconLocation = "$exe,0"
$shortcut.Save()

explorer.exe $path # started by the desktop, so it outlives this window
'Claude Call is running: its icon is by the clock. Double-click "Claude Call" on the desktop for the settings.'
