using System.Net;
using System.Text;

namespace SufiChain.SufiPlatform.CLI.Auth;

public static class LoopbackCodeListener
{
    public static Task<string> WaitForCodeAsync(string expectedState, CancellationToken cancellationToken = default) =>
        WaitForCodeAsync(
            expectedState,
            AuthorizationCodeLogin.RedirectUri,
            AuthorizationCodeLogin.DefaultLoopbackTimeout,
            cancellationToken);

    public static async Task<string> WaitForCodeAsync(
        string expectedState,
        string redirectUri,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(expectedState))
        {
            throw new ArgumentException("A login state is required.", nameof(expectedState));
        }

        if (timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout), "The login timeout must be positive.");
        }

        var prefix = redirectUri.TrimEnd('/') + "/";
        using var listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();
        try
        {
            var contextTask = listener.GetContextAsync();
            var completed = await Task.WhenAny(contextTask, Task.Delay(timeout, cancellationToken));
            if (completed != contextTask)
            {
                listener.Stop();
                cancellationToken.ThrowIfCancellationRequested();
                throw new TimeoutException(
                    $"No login response arrived within {timeout.TotalSeconds:0} seconds.");
            }

            var context = await contextTask;
            var code = context.Request.QueryString["code"];
            var state = context.Request.QueryString["state"];
            var error = context.Request.QueryString["error"];
            var mismatch = !string.Equals(state, expectedState, StringComparison.Ordinal);
            var failed = mismatch || !string.IsNullOrEmpty(error) || string.IsNullOrEmpty(code);
            var message = mismatch
                ? "The login response state did not match."
                : string.IsNullOrEmpty(error)
                    ? "The console did not return a code."
                    : error;
            var body = Encoding.UTF8.GetBytes(failed
                ? "Login failed. You can close this window."
                : "Signed in. You can close this window.");
            context.Response.StatusCode = failed ? 400 : 200;
            context.Response.ContentType = "text/plain; charset=utf-8";
            context.Response.KeepAlive = false;
            context.Response.ContentLength64 = body.Length;
            await context.Response.OutputStream.WriteAsync(body, cancellationToken);
            context.Response.OutputStream.Close();
            context.Response.Close();
            if (failed)
            {
                throw new InvalidOperationException(message);
            }

            return code!;
        }
        finally
        {
            if (listener.IsListening)
            {
                listener.Stop();
            }
        }
    }
}
