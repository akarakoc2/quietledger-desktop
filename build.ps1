$ErrorActionPreference = 'Stop'
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compilerPath /nologo /target:winexe "/win32icon:$PSScriptRoot\StudyTimer.ico" "/out:$PSScriptRoot\StudyTimer.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /reference:System.Windows.Forms.DataVisualization.dll "$PSScriptRoot\StudyTimer.cs"
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Write-Output "Built $PSScriptRoot\StudyTimer.exe"
