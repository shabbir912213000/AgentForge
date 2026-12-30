# Run from the repository root with PowerShell 7.
param([ValidateSet('infra','preflight','migrate','reset','api','worker','full','stop','down','build','sign-in','sign-out-all')]$Action)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
. ./deploy/profile.ps1
if ($env:AF_SERVICE -and $Action -in 'sign-in','sign-out-all','migrate','reset','preflight') {
    throw 'Service processes cannot administer the host'
}

function Protect-FixtureFile([string]$Path) {
    # Restrict a new file before writing credentials. Upgrade existing S1 files
    # when preparing the installation. Do not adopt another Windows user's file.
    if (!(Test-Path -LiteralPath $Path)) { New-Item -ItemType File -Path $Path | Out-Null }
    if ((Get-Item -LiteralPath $Path -Force).LinkType) { throw 'Expected a regular fixture file' }
    if (!$IsWindows) { chmod 600 $Path; return }
    $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User
    $item = Get-Item -LiteralPath $Path -Force
    $acl = [IO.FileSystemAclExtensions]::GetAccessControl($item)
    if ($acl.GetOwner([Security.Principal.SecurityIdentifier]) -ne $sid) { throw 'Unexpected fixture owner' }
    $acl.SetAccessRuleProtection($true, $false)
    foreach ($rule in $acl.GetAccessRules($true, $false, [Security.Principal.SecurityIdentifier])) {
        $acl.RemoveAccessRuleSpecific($rule)
    }
    $acl.SetAccessRule([Security.AccessControl.FileSystemAccessRule]::new($sid, 'FullControl', 'Allow'))
    [IO.FileSystemAclExtensions]::SetAccessControl($item, $acl)
    $protected = [IO.FileSystemAclExtensions]::GetAccessControl($item)
    $entries = $protected.GetAccessRules($true, $true, [Security.Principal.SecurityIdentifier])
    if (!$protected.AreAccessRulesProtected -or $entries.Count -ne 1 -or $entries[0].IdentityReference -ne $sid) {
        throw 'Failed to isolate fixture credentials'
    }
}

if ($Action -in 'infra','build' -and !(Test-Path $file)) {
    New-Item -Type Directory -Force $directory | Out-Null
    if (!$IsWindows) { chmod 700 $directory }
    Protect-FixtureFile $file
    "AF_ID=$(New-Guid)" | Set-Content $file
    foreach ($key in 'OWNER','SERVICE','ENGINE') {
        "AF_$key=$([Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24)))" | Add-Content $file
    }
}
if ($Action -in 'infra','build') {
    Protect-FixtureFile $file
    # Upgrade existing fixtures once. Never copy the connector key into service.env.
    if (!(Select-String -LiteralPath $file -Pattern '^AF_CONNECTOR_KEY=' -Quiet)) {
        "AF_CONNECTOR_KEY=$([Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)))" | Add-Content $file
    }
    Protect-FixtureFile $connectorFile
    Get-Content $file | Where-Object { $_ -match '^AF_CONNECTOR_KEY=' } | Set-Content $connectorFile
    Protect-FixtureFile $serviceFile
    Get-Content $file | Where-Object { $_ -match '^AF_(ID|SERVICE)=' } | Set-Content $serviceFile
}
if ($Action -eq 'build') {
    dotnet publish src/AgentForge.Api -c Release -o .local/publish/api --no-restore -p:UseAppHost=false
    dotnet publish src/AgentForge.Worker -c Release -o .local/publish/worker --no-restore -p:UseAppHost=false
    Copy-Item deploy/compose/Dockerfile,deploy/compose/.dockerignore .local/publish/
    New-Item -ItemType Directory -Force .local/publish/api/wwwroot | Out-Null
    Copy-Item src/console/dist/* .local/publish/api/wwwroot -Recurse -Force
    docker @compose --profile full build api
    return
}
switch ($Action) {
    infra { docker @compose up -d --wait db temporal; return }
    full { docker @compose --profile full up -d --no-deps api worker; return }
    stop { docker @compose --profile full stop api worker; return }
    down { docker @compose --profile full down; return }
}
$env:AF_PROFILE = 'hybrid'
$env:AF_OWNER = $null
$env:AF_SERVICE = $null
$env:AF_ENGINE = $null
$env:AF_CONNECTOR_KEY = $null
if ($Action -eq 'api') { $env:AF_CONNECTOR_KEY = (Get-Content $connectorFile).Split('=')[1] }
$env:AF_MOUNT = Join-Path $PWD $directory
if ($Action -in 'api','worker') { $file = $serviceFile }
foreach ($line in Get-Content $file) {
    $name,$value = $line.Split('=')
    if ($name -eq 'AF_ID' -or ($name -eq 'AF_SERVICE' -and $Action -in 'api','worker') -or
        ($name -eq 'AF_OWNER' -and $Action -in 'preflight','migrate','reset','sign-in','sign-out-all')) {
        [Environment]::SetEnvironmentVariable($name,$value)
    }
}
$api = 'src/AgentForge.Api/bin/Debug/net10.0/AgentForge.Api.dll'
try {
    switch ($Action) {
        api { dotnet $api }
        worker { dotnet src/AgentForge.Worker/bin/Debug/net10.0/AgentForge.Worker.dll }
        reset { dotnet $api reset --fictional }
        default { dotnet $api $Action }
    }
} finally {
    $env:AF_CONNECTOR_KEY = $null
    $env:AF_OWNER = $null
    $env:AF_SERVICE = $null
}
