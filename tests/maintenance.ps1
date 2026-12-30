# Test the CLI before starting either service. Never reset the database.
$ErrorActionPreference = 'Stop'
$api = 'src/AgentForge.Api/bin/Debug/net10.0/AgentForge.Api.dll'
$env:AF_PROFILE = 'hybrid'
$env:AF_MOUNT = "$PWD/.local/missing-$(New-Guid)"
$env:AF_OWNER = $null
$env:AF_SERVICE = $null
$PSNativeCommandUseErrorActionPreference = $false
$diagnostic = dotnet $api preflight 2>&1
if ($LASTEXITCODE -ne 1 -or "$diagnostic" -notmatch 'Missing mount') { throw 'Missing mount not reported' }
$env:AF_MOUNT = "$PWD/.local"
$diagnostic = dotnet $api migrate 2>&1
if ($LASTEXITCODE -ne 1 -or "$diagnostic" -notmatch 'Missing AF_OWNER') { throw 'Expected host-only command' }
$env:AF_SERVICE = 'service-only'
$diagnostic = dotnet $api migrate 2>&1
if ($LASTEXITCODE -ne 1 -or "$diagnostic" -notmatch 'Service processes cannot') { throw 'Expected service refusal' }
foreach ($operation in 'sign-in','sign-out-all') {
    $diagnostic = dotnet $api $operation 2>&1
    if ($LASTEXITCODE -ne 1 -or "$diagnostic" -notmatch 'Service processes cannot') { throw 'Expected service refusal' }
}
$env:AF_SERVICE = $null
$env:AF_PROFILE = 'live'
$diagnostic = dotnet $api preflight 2>&1
if ($LASTEXITCODE -ne 1 -or "$diagnostic" -notmatch 'Fictional host only') { throw 'Expected fictional profile guard' }
$PSNativeCommandUseErrorActionPreference = $true
pwsh -NoProfile -File deploy/fixture.ps1 preflight
pwsh -NoProfile -File deploy/fixture.ps1 migrate
$second = pwsh -NoProfile -File deploy/fixture.ps1 migrate
if ("$second" -notmatch 'Migrations applied: 0') { throw 'Migration was not idempotent' }
pwsh -NoProfile -File deploy/fixture.ps1 sign-in | Out-Null
pwsh -NoProfile -File deploy/fixture.ps1 sign-out-all | Out-Null
Write-Host 'Offline diagnostics, service denial, profile guard and repeat migration passed'
