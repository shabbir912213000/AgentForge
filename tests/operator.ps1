# Sign in against a local fixture. Keep all bearer material in memory and out
# of command lines, URLs, diagnostic output and the returned object display.
function Connect-FixtureOperator([string]$Origin = 'http://127.0.0.1:5080') {
    if ($Origin -cnotin 'http://127.0.0.1:5080', 'http://127.0.0.1:15080') { throw 'Expected fixture loopback' }
    $landing = Invoke-WebRequest "$Origin/sign-in" -SessionVariable browser -MaximumRedirection 0
    $proof = $landing.Headers['X-AgentForge'][0]
    $output = pwsh -NoProfile -File deploy/fixture.ps1 sign-in
    if ($LASTEXITCODE -ne 0 -or $output[0] -cnotmatch '^[A-F0-9]{32}$') { throw 'Host sign-in unavailable' }
    $headers = @{ Origin = $Origin; 'X-AgentForge' = $proof }
    $body = @{ code = $output[0] } | ConvertTo-Json
    Invoke-WebRequest "$Origin/api/v1/session" -Method Post -Headers $headers -WebSession $browser -Body $body `
        -ContentType 'application/json' -MaximumRedirection 0 | Out-Null
    $session = Invoke-RestMethod "$Origin/api/v1/session" -WebSession $browser -MaximumRedirection 0
    $headers['X-AgentForge'] = $session.requestToken
    return @{ WebSession = $browser; Headers = $headers; MaximumRedirection = 0 }
}
