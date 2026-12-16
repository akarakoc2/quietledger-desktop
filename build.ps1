param([string]$Destination = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
$target = Join-Path $Destination 'StudyTimer.exe'
$files = @('StudyTimer.cs','Desktop.cs','Journal.cs') | ForEach-Object {Join-Path $PSScriptRoot $_}
& "$framework\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 "/out:$target" "/win32icon:$PSScriptRoot\StudyTimer.ico" "/win32manifest:$PSScriptRoot\desktop.manifest" "/lib:$framework\WPF" /r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,System.Drawing.dll,System.Web.Extensions.dll,System.Windows.Forms.dll $files
if($LASTEXITCODE -ne 0){throw 'Build failed.'}
Write-Output "Built $target"
