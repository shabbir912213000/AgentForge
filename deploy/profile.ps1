# Shared by the host CLI, Compose commands and the local test harness.
$directory = '.local'
$project = 'agentforge-fictional'
if ($env:AF_DISPOSABLE) {
    if ($env:AF_DISPOSABLE -cnotmatch '^[a-f0-9]{32}$') { throw 'Invalid test project' }
    $project = "agentforge-test-$env:AF_DISPOSABLE"
    $directory = ".local/$project"
}
$file = "$directory/fixture.env"
$serviceFile = "$directory/service.env"
$connectorFile = "$directory/connector.env"
$compose = @('compose','-p',$project,'--env-file',$file,'-f','deploy/compose/compose.yaml')
if ($env:AF_DISPOSABLE) { $compose += @('-f','deploy/compose/disposable.yaml') }
