# Run from the repository root while the full Compose fixture is serving.
# Include any custom, host-only aliases configured by the installation.
param([string[]]$HostAlias = @())
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
. ./deploy/profile.ps1
foreach ($name in $HostAlias) {
    if ($name -cnotmatch '^[a-zA-Z0-9][a-zA-Z0-9.-]*$') { throw 'Expected a host alias' }
}
$script = @'
set -eu
command -v getent >/dev/null
command -v nc >/dev/null
probe() {
    # Present the operator Host even from an untrusted container. A refusal
    # must survive that spoof, independently of the browser's Origin policy.
    # BusyBox wget follows redirects. Keep nc stdin open for the reply.
    (printf 'GET /api/v1/installation HTTP/1.1\r\nHost: 127.0.0.1:5080\r\nConnection: close\r\n\r\n'; sleep 1) |
        nc -w 3 "$1" "$2" 2>/dev/null | awk 'NR == 1 {print $2; exit}'
}
# Positive control for this probe and the isolation of the inner network port.
case "$(probe api 8080)" in
    401) ;;
    *) echo "Expected the internal API to reject the anonymous probe"; exit 1 ;;
esac
addresses=$(
    for host in bridge.agentforge.test host.docker.internal gateway.docker.internal host.containers.internal \
                docker.for.mac.localhost docker.for.win.localhost "$@"; do
        getent hosts "$host" 2>/dev/null | awk '{print $1}'
        getent ahosts "$host" 2>/dev/null | awk '{print $1}'
    done
    ip route show default | awk '{print $3}'
)
checked=0
blocked=0
for address in $(printf '%s\n' "$addresses" | sort -u); do
    case "$(probe "$address" 5080)" in
        "") blocked=$((blocked+1)) ;;
        401|403) ;;
        *) echo "Unexpected response to a container request"; exit 1 ;;
    esac
    checked=$((checked+1))
done
test "$checked" -gt 0
echo "Host addresses checked: $checked. Unreachable: $blocked. Refused: $((checked-blocked))."
# Keep the final PowerShell line ending inside this comment.
'@
$script.Replace("`r",'') | docker run --rm -i --network "${project}_default" --add-host bridge.agentforge.test:host-gateway `
    --user nobody --entrypoint sh postgres:16.10-alpine -s -- @HostAlias
