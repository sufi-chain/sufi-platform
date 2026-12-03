using System.Net;
using System.Text;

namespace SufiChain.SufiPlatform.CLI.Commands;

internal static class LoopbackCodeListener
{
    public static async Task<string> WaitForCodeAsync(CancellationToken cancellationToken)
    {
        using var listener = new HttpListener();
        listener.Prefixes.Add(AuthorizationCodeLoginPrefix());
        listener.Start();
        var context = await listener.GetContextAsync().WaitAsync(cancellationToken);
        var code = context.Request.QueryString["code"];
        var error = context.Request.QueryString["error"];
        var body = Encoding.UTF8.GetBytes("Signed in. You can close this window.");
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.OutputStream.WriteAsync(body, cancellationToken);
        context.Response.Close();
        if (!string.IsNullOrEmpty(error) || string.IsNullOrEmpty(code))
        {
            throw new InvalidOperationException(string.IsNullOrEmpty(error)
                ? "The console did not return a code."
                : error);
        }

        return code;
    }

    private static string AuthorizationCodeLoginPrefix() =>
        SufiChain.SufiPlatform.CLI.Auth.AuthorizationCodeLogin.RedirectUri.TrimEnd('/') + "/";
}
