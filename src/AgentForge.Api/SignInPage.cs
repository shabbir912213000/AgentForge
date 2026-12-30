using System.Security.Cryptography;

namespace AgentForge.Api;

// Self-contained public challenge. The console bundle and its assets are private.
static class SignInPage
{
    public static IResult Render(HttpContext ctx, string token, string receipt)
    {
        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
        ctx.Response.Headers.ContentSecurityPolicy =
            $"default-src 'none'; connect-src 'self'; script-src 'nonce-{nonce}'; style-src 'nonce-{nonce}'; " +
            "base-uri 'none'; frame-ancestors 'none'; form-action 'none'";
        return Results.Content($$"""
            <!doctype html>
            <html lang="en"><head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width,initial-scale=1">
            <title>Sign in · AgentForge</title>
            <style nonce="{{nonce}}">
            body { margin:0; background:#f5f7fa; font:16px/1.55 system-ui,sans-serif; color:#1c283c }
            header { padding:18px 5%; background:#13223b; color:white; font-size:20px; font-weight:700 }
            span { color:#72dec8 }
            main { margin:10vh auto; width:min(440px,90%); background:white; border:1px solid #dce2eb; border-radius:12px }
            form { padding:clamp(18px,5vw,36px) }
            h1 { margin:0; font-size:28px; letter-spacing:-1px }
            p { color:#485973 }
            code { display:block; padding:12px; border-radius:6px; background:#f5f7fa; overflow-wrap:anywhere }
            label { font-weight:600 }
            input,button { font:inherit; border:1px solid #9baac2; border-radius:7px; padding:10px 14px }
            input { display:block; margin:6px 0 16px; width:100%; box-sizing:border-box }
            button { cursor:pointer; border:none; color:white; background:#164dbc; font-weight:600 }
            button:disabled { opacity:.6 }
            [role=alert] { color:#aa1b35; margin-bottom:0 }
            </style></head>
            <body><header><span aria-hidden="true">◆</span> AgentForge</header>
            <main><form method="post" autocomplete="off">
            <h1>Sign in to AgentForge</h1>
            <p>Run this command on the host, then paste the single-use code here.</p>
            <code>pwsh -File deploy/fixture.ps1 sign-in</code>
            <p>Keep this code private. It expires after a short time.</p>
            <label for="code">Sign-in code</label>
            <input id="code" type="password" autocomplete="one-time-code" required autofocus>
            <button>Sign in</button>
            <p role="alert"></p>
            </form></main>
            <script nonce="{{nonce}}">
            const input = document.querySelector("input")
            const button = document.querySelector("button")
            const alert = document.querySelector("[role=alert]")
            document.querySelector("form").onsubmit = async event => {
                event.preventDefault()
                const body = JSON.stringify({ code: input.value.trim() })
                input.value = ""
                button.disabled = true
                alert.textContent = ""
                try {
                    const response = await fetch("/api/v1/session", {
                        method: "POST",
                        headers: { "Content-Type": "application/json", "X-AgentForge": "{{token}}" },
                        body
                    })
                    if (response.ok) {
                        location.replace("/{{receipt}}")
                        return
                    }
                    alert.textContent = response.status === 401
                        ? "Code invalid or expired. Request a new code on the host."
                        : "Sign-in unavailable. Reload this page before retrying."
                } catch {
                    alert.textContent = "Connection lost. Reload to check whether you signed in."
                }
                button.disabled = false
                input.focus()
            }
            </script></body></html>
            """, "text/html");
    }
}
