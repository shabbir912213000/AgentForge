# Begin with stopped containers and an already built image. Keep the data volume.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$timer = [Diagnostics.Stopwatch]::StartNew()
./deploy/fixture.ps1 infra
"Containers healthy after {0:F2}s" -f $timer.Elapsed.TotalSeconds
pwsh -NoProfile -File deploy/fixture.ps1 preflight
pwsh -NoProfile -File deploy/fixture.ps1 migrate
./deploy/fixture.ps1 full
$url = 'http://127.0.0.1:5080/api/v1'
do {
    if ($timer.Elapsed.TotalSeconds -gt 180) { throw 'API startup timed out' }
    try { $installation = Invoke-RestMethod "$url/installation" } catch { Start-Sleep -Milliseconds 250 }
} until ($installation)
if ($installation.profile -ne 'compose') { throw 'Wrong profile' }
"API ready after {0:F2}s" -f $timer.Elapsed.TotalSeconds
function Send-FixtureCommand($path,$json) {
    Invoke-RestMethod "$url/$path" -Method Post -ContentType 'application/json' -Body $json -Headers @{
        'X-AgentForge' = 'fictional'
        'Idempotency-Key' = "$(New-Guid)"
    }
}
$receipt = Send-FixtureCommand runs '{"label":"Startup measurement"}'
$run = "runs/$($receipt.runId)"
do {
    Start-Sleep -Milliseconds 250
    if ($timer.Elapsed.TotalSeconds -gt 240) { throw 'Worker startup timed out' }
    $snapshot = Invoke-RestMethod "$url/$run"
} until ($snapshot.stage -eq 'Waiting')
"First durable wait after {0:F2}s" -f $timer.Elapsed.TotalSeconds
Send-FixtureCommand "$run/resume" '{"expectedRevision":1}' | Out-Null
do {
    Start-Sleep -Milliseconds 250
    if ($timer.Elapsed.TotalSeconds -gt 270) { throw 'Resume timed out' }
} until ((Invoke-RestMethod "$url/$run").stage -eq 'Completed')
"First completion after {0:F2}s" -f $timer.Elapsed.TotalSeconds
