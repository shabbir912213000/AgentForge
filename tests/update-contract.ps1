# Run at the repository root against the signed-in host's local fixture.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
. ./tests/operator.ps1
$operator = Connect-FixtureOperator
try {
    Invoke-WebRequest http://127.0.0.1:5080/openapi/v1.json @operator -OutFile contracts/v1.json
    npm --prefix src/console run generate
} finally {
    Invoke-WebRequest http://127.0.0.1:5080/api/v1/session @operator -Method Delete | Out-Null
}
