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
. ./tests/operator.ps1
do {
    if ($timer.Elapsed.TotalSeconds -gt 180) { throw 'API startup timed out' }
    try { $live = Invoke-RestMethod 'http://127.0.0.1:5080/live' } catch { Start-Sleep -Milliseconds 250 }
} until ($live -eq 'up')
$operator = Connect-FixtureOperator
$installation = Invoke-RestMethod "$url/installation" @operator
if ($installation.profile -ne 'compose') { throw 'Wrong profile' }
"API ready after {0:F2}s" -f $timer.Elapsed.TotalSeconds
function Send-FixtureCommand($path,$json) {
    $operator.Headers['Idempotency-Key'] = "$(New-Guid)"
    Invoke-RestMethod "$url/$path" @operator -Method Post -ContentType 'application/json' -Body $json
}
$receipt = Send-FixtureCommand runs '{"label":"Startup measurement"}'
$run = "runs/$($receipt.runId)"
do {
    Start-Sleep -Milliseconds 250
    if ($timer.Elapsed.TotalSeconds -gt 240) { throw 'Worker startup timed out' }
    $snapshot = Invoke-RestMethod "$url/$run" @operator
} until ($snapshot.stage -eq 'Waiting')
"First durable wait after {0:F2}s" -f $timer.Elapsed.TotalSeconds
Send-FixtureCommand "$run/resume" '{"expectedRevision":1}' | Out-Null
do {
    Start-Sleep -Milliseconds 250
    if ($timer.Elapsed.TotalSeconds -gt 270) { throw 'Resume timed out' }
} until ((Invoke-RestMethod "$url/$run" @operator).stage -eq 'Completed')
Invoke-WebRequest "$url/session" @operator -Method Delete | Out-Null
"First completion after {0:F2}s" -f $timer.Elapsed.TotalSeconds
