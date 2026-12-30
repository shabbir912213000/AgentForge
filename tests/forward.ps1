# Start the operator's SSH forward to the same running fixture first.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
. ./tests/operator.ps1
$origin = 'http://127.0.0.1:15080'
$endpoint = "$origin/api/v1/session"
$anonymous = Invoke-WebRequest $endpoint -MaximumRedirection 0 -SkipHttpErrorCheck
if ($anonymous.StatusCode -ne 401) { throw 'Forwarding must still require a session' }
$operator = Connect-FixtureOperator $origin
try {
    $page = Invoke-WebRequest "$origin/" @operator
    if ($page.StatusCode -ne 200 -or $page.Content -notmatch 'id="root"') { throw 'Console unavailable' }
    $installation = Invoke-RestMethod "$origin/api/v1/installation" @operator
    if (!$installation.id) { throw 'No installation through the tunnel' }

    $operator.Headers.Origin = 'http://foreign.invalid'
    $response = Invoke-WebRequest $endpoint @operator -Method Delete -SkipHttpErrorCheck
    if ($response.StatusCode -ne 403) { throw 'Forwarded foreign change accepted' }
    $operator.Headers.Origin = $origin
    $operator.Headers['X-AgentForge'] = 'fictional'
    $response = Invoke-WebRequest $endpoint @operator -Method Delete -SkipHttpErrorCheck
    if ($response.StatusCode -ne 403) { throw 'Forwarded forged change accepted' }

    $socket = [Net.WebSockets.ClientWebSocket]::new()
    $timeout = [Threading.CancellationTokenSource]::new([TimeSpan]::FromSeconds(10))
    try {
        $socket.Options.Cookies = $operator.WebSession.Cookies
        $socket.Options.SetRequestHeader('Origin', $origin)
        $socket.ConnectAsync('ws://127.0.0.1:15080/api/v1/updates', $timeout.Token).GetAwaiter().GetResult() | Out-Null
        if ($socket.State -ne 'Open') { throw 'Forwarded WebSocket unavailable' }
    } finally {
        $socket.Dispose()
        $timeout.Dispose()
    }
} finally {
    $operator.Headers.Origin = $origin
    $operator.Headers['X-AgentForge'] = (Invoke-RestMethod $endpoint @operator).requestToken
    Invoke-WebRequest $endpoint @operator -Method Delete | Out-Null
}
if ((Invoke-WebRequest $endpoint @operator -SkipHttpErrorCheck).StatusCode -ne 401) { throw 'Sign-out ineffective' }
Write-Host 'Forwarded console, API, antiforgery, origin, WebSocket and sign-out checks passed'
