# Build the app to a temporary file and run every capture in tests\fixtures through the
# cross-check. Each capture lists the flags it should raise in "expect".
#
# The app is a window program with no console, so it writes its results to a file; this
# prints that file and removes both it and the temporary build.

$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
if (-not $here) { $here = Split-Path -Parent $MyInvocation.MyCommand.Path }
$repo = Split-Path -Parent $here

$exe = Join-Path $env:TEMP ('AutoPapersPlease-test-' + [guid]::NewGuid().ToString('N') + '.exe')
$out = [IO.Path]::ChangeExtension($exe, '.txt')
try {
    & (Join-Path $repo 'app\tools\build.ps1') -Out $exe -Quiet
    $run = Start-Process -FilePath $exe -ArgumentList @('--test', "`"$(Join-Path $here 'fixtures')`"", "`"$out`"") -Wait -PassThru
    Get-Content -LiteralPath $out
    $failed = $run.ExitCode
}
finally {
    Remove-Item -LiteralPath $exe, $out -ErrorAction SilentlyContinue
}
exit $failed
