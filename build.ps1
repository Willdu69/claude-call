# Builds ClaudeCall.exe, next to this script, with the C# compiler Windows ships.
$ErrorActionPreference = 'Stop'

$net = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
$libraries = 'PresentationCore', 'PresentationFramework', 'WindowsBase', 'System.Xaml', 'UIAutomationClient', 'UIAutomationTypes', 'System.Windows.Forms', 'System.Drawing' | ForEach-Object { "/r:$_.dll" }
& "$net\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize /out:"$PSScriptRoot\ClaudeCall.exe" /win32icon:"$PSScriptRoot\icon.ico" /lib:"$net\WPF" $libraries "$PSScriptRoot\src\*.cs"
if ($LASTEXITCODE) { throw 'Claude Call did not compile' }
