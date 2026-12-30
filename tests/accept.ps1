param([ValidateSet('hybrid','compose')]$Profile = 'hybrid', [switch]$SettingsOnly, [switch]$GatewayOnly,
    [switch]$PermissionsOnly, [switch]$ControlsOnly, [switch]$ViewsOnly)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$env:TEST_PROFILE = $Profile
$env:TEST_ROOT = "$PWD"
$env:AF_PROFILE = 'hybrid'
. ./deploy/profile.ps1
if (!$env:AF_DISPOSABLE) { throw 'Use tests/verify.ps1 to isolate the fault injection suite.' }
$env:TEST_COMPOSE_ARGS = $compose -join ' '
$env:TEST_CONNECTOR_FILE = Join-Path $PWD $connectorFile
foreach ($line in Get-Content $serviceFile) {
    $name,$value = $line.Split('=')
    if ($name -in 'AF_ID','AF_SERVICE') { [Environment]::SetEnvironmentVariable($name,$value) }
}
$env:AF_OWNER = $null
$env:AF_ENGINE = $null
$timer = [Diagnostics.Stopwatch]::StartNew()
try {
    $filter = if ($GatewayOnly) { 'Category=Acceptance&Slice=Gateway' }
        elseif ($PermissionsOnly) { 'Category=Acceptance&Slice=Permissions' }
        elseif ($ControlsOnly) { 'Category=Acceptance&Slice=Controls' }
        elseif ($ViewsOnly) { 'Category=Acceptance&Slice=Views' }
        elseif ($SettingsOnly) { 'Category=Acceptance&Slice=Settings' }
        else { 'Category=Acceptance' }
    dotnet test --no-build --filter $filter --logger 'console;verbosity=detailed'
} finally {
    if ($Profile -eq 'compose') { ./deploy/fixture.ps1 stop }
    Write-Host "$Profile elapsed $($timer.Elapsed.TotalSeconds) s"
}
