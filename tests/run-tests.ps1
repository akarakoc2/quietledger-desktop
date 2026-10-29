param([string]$ResultDirectory)
$ErrorActionPreference = 'Stop'
$appDirectory = Split-Path $PSScriptRoot -Parent
$workspaceDirectory = $appDirectory
if (-not $ResultDirectory) {
    $runName = 'run-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [guid]::NewGuid().ToString('N').Substring(0,8)
    $ResultDirectory = Join-Path $workspaceDirectory "test-results\$runName"
}
$ResultDirectory = [System.IO.Path]::GetFullPath($ResultDirectory)
New-Item -ItemType Directory -Path $ResultDirectory -Force | Out-Null
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Copy-Item -LiteralPath (Join-Path $appDirectory 'StudyTimer.cs') -Destination (Join-Path $ResultDirectory 'StudyTimer.snapshot.cs')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'BackendTests.cs') -Destination (Join-Path $ResultDirectory 'BackendTests.snapshot.cs')
$libraryPath = Join-Path $ResultDirectory 'StudyTimer.dll'
& $compilerPath /nologo /target:library "/out:$libraryPath" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /reference:System.Windows.Forms.DataVisualization.dll (Join-Path $ResultDirectory 'StudyTimer.snapshot.cs')
if ($LASTEXITCODE -ne 0) { throw 'App snapshot did not compile.' }
$testPath = Join-Path $ResultDirectory 'BackendTests.exe'
& $compilerPath /nologo /target:exe "/out:$testPath" "/reference:$libraryPath" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll (Join-Path $ResultDirectory 'BackendTests.snapshot.cs')
if ($LASTEXITCODE -ne 0) { throw 'Backend tests did not compile.' }
& $testPath $ResultDirectory
$testExitCode = $LASTEXITCODE
Write-Output "Results: $ResultDirectory"
exit $testExitCode

