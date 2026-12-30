namespace AgentForge.Api;

static class Errors
{
    public static IResult Problem(HttpContext ctx, string code, int status) =>
        Results.Problem(title: code, statusCode: status, detail: code switch
        {
            "key_conflict" => "Retry with the original payload or choose a new key.",
            "stale_revision" or "resume_pending" => "Refresh the run before resuming.",
            "unavailable" => "Retry with the same key when the service recovers.",
            "forbidden" => "Reload the local console to obtain a fresh request token.",
            "sign_in_required" => "Sign in using a code from the host.",
            "invalid_code" => "Issue a new sign-in code on the host.",
            "invalid_request" => "Check the command key and request fields.",
            "scope_mismatch" => "Choose the project and its matching tracker and connection.",
            "settings_stale" => "Reload Settings and review the latest revision before submitting.",
            "permission_stale" => "Refresh Inbox and review the current operation, deadline and permissions.",
            "read_unresolved" => "Return the outstanding simulated result in Operations before approving another read.",
            "controls_stale" => "Refresh the dispatch controls and review the queue before resuming.",
            "emergency_hold" => "External operations are on hold. Inspect the emergency hold in Operations.",
            "dispatch_paused" => "Review the applicable dispatch pauses in Operations.",
            "invalid_settings" => "Check the repositories, targets, filter and every reader action.",
            "preview_required" => "Preview these exact settings before saving.",
            "invalid_credential" => "Enter a fictional value beginning with fictional- followed by 8 to 96 letters or digits.",
            "connection_unavailable" => "Check the local key and enter a new fictional credential.",
            _ => "Check the installation and identifier."
        }, extensions: new Dictionary<string, object?> { ["code"] = code, ["correlationId"] = ctx.TraceIdentifier });
}
