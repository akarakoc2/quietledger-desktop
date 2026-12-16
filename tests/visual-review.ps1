$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$out=Join-Path $root 'test-results\visual'
New-Item -ItemType Directory -Force -Path $out | Out-Null
& "$root\build.ps1" -Destination $out
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
& "$framework\csc.exe" /nologo /target:winexe "/out:$out\Review.exe" "/r:$out\StudyTimer.exe" "/lib:$framework\WPF" /r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,System.Drawing.dll,System.Web.Extensions.dll,System.Windows.Forms.dll "$PSScriptRoot\VisualReview.cs"
if ($LASTEXITCODE -ne 0){throw 'Review build failed'}
$check=Start-Process -FilePath "$out\Review.exe" -WindowStyle Hidden -Wait -PassThru
if($check.ExitCode -ne 0){Get-Content "$out\review-error.txt"
throw 'Review failed'}
