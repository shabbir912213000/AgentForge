# From the root after locked builds and Playwright setup, with development services stopped.
# Tag each fictional journey (including its browser checks) with both xUnit traits:
# [Fact, Trait("Category", "Acceptance"), Trait("Slice", "S3.1")]
# Pass one ID or a single comma-separated argument, e.g. -Item S3.1,S3.2
# Keep live qualification outside this suite.
param([Parameter(Mandatory)][string]$Item)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$items = $Item.Split(',')
$seen = [Collections.Generic.HashSet[string]]::new()
foreach ($slice in $items) {
    if ($slice -cnotmatch '\AS(?:3\.[1-4]|4\.[1-5]|5\.[1-7]|6\.[1-3]|8\.[1-5])\z' -or !$seen.Add($slice)) {
        throw 'Expected distinct fictional backlog IDs separated by commas'
    }
}

# Compose gives inherited values precedence over the disposable project's env file.
foreach ($variable in Get-ChildItem Env:AF_*) {
    [Environment]::SetEnvironmentVariable($variable.Name, $null)
}
$disposable = [Guid]::NewGuid().ToString('N')
$env:AF_DISPOSABLE = $disposable
. ./deploy/profile.ps1
if ($project -cne "agentforge-test-$disposable" -or $directory -cne ".local/$project" -or
    (Test-Path -LiteralPath $directory)) { throw 'Expected a fresh disposable fixture' }

function Invoke-DisposableFixture($Action) {
    # fixture.ps1 resolves the project from the environment on every call, including teardown.
    $env:AF_DISPOSABLE = $disposable
    $env:AF_SERVICE = $null
    ./deploy/fixture.ps1 $Action
}

function Invoke-SliceCheck($Slice, $Profile) {
    $env:TEST_PROFILE = $Profile
    foreach ($line in Get-Content -LiteralPath $serviceFile) {
        $name,$value = $line.Split('=')
        if ($name -in 'AF_ID','AF_SERVICE') { [Environment]::SetEnvironmentVariable($name,$value) }
    }
    $log = "$Slice-$Profile.trx"
    if (Test-Path -LiteralPath "$directory/$log") { throw "Unexpected existing report $log" }
    dotnet test tests/AgentForge.Tests --no-build --filter "Category=Acceptance&Slice=$Slice" `
        --results-directory (Join-Path $PWD $directory) --logger "trx;LogFileName=$log"

    # VSTest can exit successfully with no matches or with skipped tests.
    [xml]$report = Get-Content -LiteralPath "$directory/$log" -Raw
    $summary = $report.TestRun.ResultSummary
    $counts = $summary.Counters
    $results = @($report.TestRun.Results.UnitTestResult)
    if ($summary.outcome -cnotin 'Completed','Passed' -or $counts.total -notmatch '^[1-9][0-9]*$' -or
        $counts.total -ne $counts.executed -or $counts.total -ne $counts.passed -or
        $counts.failed -ne '0' -or $counts.notExecuted -ne '0' -or
        $results.Count -ne $counts.total -or ($results | Where-Object outcome -cne 'Passed')) {
        throw "$Slice $Profile requires at least one matching test and every result must pass"
    }
    Write-Host "$Slice $Profile passed $($counts.passed)"
}

try {
    Invoke-DisposableFixture build
    Invoke-DisposableFixture infra
    Invoke-DisposableFixture migrate

    $env:TEST_ROOT = "$PWD"
    $env:TEST_COMPOSE_ARGS = $compose -join ' '
    $env:TEST_CONNECTOR_FILE = Join-Path $PWD $connectorFile
    $env:AF_PROFILE = 'hybrid'
    foreach ($slice in $items) { Invoke-SliceCheck $slice hybrid }
    foreach ($slice in $items) {
        # Keep the database and Temporal running, but release the preceding API and worker.
        if ($slice -ne $items[0]) { Invoke-DisposableFixture stop }
        Invoke-SliceCheck $slice compose
    }
} finally {
    $env:AF_SERVICE = $null
    if (Test-Path -LiteralPath $file) {
        Invoke-DisposableFixture down
        # Keep the private reports, discard this invocation's generated secrets.
        foreach ($path in $file,$serviceFile,$connectorFile) {
            if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
        }
    }
}
