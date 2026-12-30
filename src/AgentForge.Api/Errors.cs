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
            _ => "Check the installation and identifier."
        }, extensions: new Dictionary<string, object?> { ["code"] = code, ["correlationId"] = ctx.TraceIdentifier });
}
