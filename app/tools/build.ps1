# Build the app and put AutoPapersPlease.exe at the top of the repo.
#
# One compiler call, with the C# compiler that ships inside Windows - no SDK, no restore, no
# intermediate folder. That compiler speaks C# 5, so the sources do too.

[CmdletBinding()]
param(
    # Where the exe goes. Defaults to the top of the repo.
    [string]$Out = '',
    [switch]$Quiet
)

$ErrorActionPreference = 'Stop'

$here = $PSScriptRoot
if (-not $here) { $here = Split-Path -Parent $MyInvocation.MyCommand.Path }
$app  = Split-Path -Parent $here
$repo = Split-Path -Parent $app
if (-not $Out) { $Out = Join-Path $repo 'AutoPapersPlease.exe' }

$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw "the .NET Framework C# compiler was not found at $compiler"
}

$sources  = Get-ChildItem -LiteralPath $app -Filter '*.cs' | ForEach-Object { $_.FullName }
$manifest = Join-Path $app 'app.manifest'

& $compiler /nologo /target:winexe /platform:x64 /optimize+ /warn:4 `
    "/win32manifest:$manifest" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll `
    "/out:$Out" $sources
if ($LASTEXITCODE -ne 0) {
    throw "build failed - if the only error is that $Out is in use, close the app and run this again"
}

if (-not $Quiet) {
    $kb = [math]::Round((Get-Item -LiteralPath $Out).Length / 1KB)
    Write-Host "built AutoPapersPlease.exe -> $Out ($kb KB)"
}
exit 0
