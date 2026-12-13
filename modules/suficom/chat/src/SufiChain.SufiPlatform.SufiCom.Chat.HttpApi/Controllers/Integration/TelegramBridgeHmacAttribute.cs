using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SufiChain.SufiPlatform.SufiCom.Connections;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Controllers.Integration;

/// <summary>
/// Validates the HMAC-SHA256 signature on ForeignHost -&gt; Iran bridge callbacks (Phase 6).
/// Applied to <see cref="TelegramBridgeController"/>. The <c>[IntegrationService]</c> anonymous
/// access is retained, but a valid signature is always required outside Development. When
/// <c>ForeignHost:Hmac:SharedKey</c> is not configured the endpoint fails closed with 503 instead
/// of accepting unsigned callbacks; only the Development environment may run without a key.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public class TelegramBridgeHmacAttribute : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var services = context.HttpContext.RequestServices;
        var configuration = services.GetService<IConfiguration>();
        var sharedKey = configuration?["ForeignHost:Hmac:SharedKey"];

        if (string.IsNullOrWhiteSpace(sharedKey))
        {
            // Local development without a ForeignHost stays open. Every other environment rejects
            // callbacks until the shared key is configured.
            var environment = services.GetService<IWebHostEnvironment>();
            if (environment is not null && environment.IsDevelopment())
            {
                return;
            }

            context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
            return;
        }

        var request = context.HttpContext.Request;
        request.EnableBuffering();

        var method = request.Method;
        var path = request.Path.Value ?? "/";
        var signature = request.Headers[TelegramHmac.SignatureHeader].ToString();
        var timestamp = request.Headers[TelegramHmac.TimestampHeader].ToString();

        if (string.IsNullOrWhiteSpace(signature) || string.IsNullOrWhiteSpace(timestamp))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        if (!TelegramHmac.IsTimestampValid(timestamp))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        byte[] body;
        request.Body.Position = 0;
        using (var ms = new MemoryStream())
        {
            await request.Body.CopyToAsync(ms);
            body = ms.ToArray();
        }

        request.Body.Position = 0;

        var expected = TelegramHmac.ComputeSignature(method, path, timestamp, body, sharedKey);
        var expectedBytes = Encoding.ASCII.GetBytes(expected.ToLowerInvariant());
        var actualBytes = Encoding.ASCII.GetBytes(signature.Trim().ToLowerInvariant());
        if (expectedBytes.Length != actualBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
        {
            context.Result = new UnauthorizedResult();
        }
    }
}
