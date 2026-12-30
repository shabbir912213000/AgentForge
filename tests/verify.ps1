# Run from the repository root after locked builds, with the development services stopped.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$env:AF_DISPOSABLE = [Guid]::NewGuid().ToString('N')
. ./deploy/profile.ps1
try {
    pwsh -NoProfile -File deploy/fixture.ps1 build
    pwsh -NoProfile -File tests/startup.ps1
    pwsh -NoProfile -File tests/container.ps1
    pwsh -NoProfile -File deploy/fixture.ps1 stop
    pwsh -NoProfile -File tests/maintenance.ps1
    $suite = [Diagnostics.Stopwatch]::StartNew()
    dotnet test --no-build --filter 'Category!=Acceptance'
    npm --prefix src/console test
    pwsh -NoProfile -File tests/accept.ps1 hybrid
    pwsh -NoProfile -File tests/accept.ps1 compose
    "Suite elapsed {0:F2}s" -f $suite.Elapsed.TotalSeconds
} finally {
    if (Test-Path $file) { pwsh -NoProfile -File deploy/fixture.ps1 down }
    $env:AF_DISPOSABLE = $null
}
