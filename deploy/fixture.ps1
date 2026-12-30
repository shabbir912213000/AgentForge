# Run from the repository root with PowerShell 7.
param([ValidateSet('infra','preflight','migrate','reset','api','worker','full','stop','down','build')]$Action)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
. ./deploy/profile.ps1
if ($Action -in 'infra','build' -and !(Test-Path $file)) {
    New-Item -Type Directory -Force $directory | Out-Null
    if (!$IsWindows) { chmod 700 $directory }
    "AF_ID=$(New-Guid)" | Set-Content $file
    foreach ($key in 'OWNER','SERVICE','ENGINE') {
        "AF_$key=$([Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24)))" | Add-Content $file
    }
}
if ($Action -in 'infra','build') {
    Get-Content $file | Where-Object { $_ -match '^AF_(ID|SERVICE)=' } | Set-Content $serviceFile
    if (!$IsWindows) { chmod 600 $file $serviceFile }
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
$env:AF_MOUNT = Join-Path $PWD $directory
if ($Action -in 'api','worker') { $file = $serviceFile }
foreach ($line in Get-Content $file) {
    $name,$value = $line.Split('=')
    if ($name -eq 'AF_ID' -or ($name -eq 'AF_SERVICE' -and $Action -in 'api','worker') -or
        ($name -eq 'AF_OWNER' -and $Action -in 'preflight','migrate','reset')) {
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
    $env:AF_OWNER = $null
    $env:AF_SERVICE = $null
}
