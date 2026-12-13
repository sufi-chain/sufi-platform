using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

/// <summary>
/// Applies <see cref="LiveChatEmbedOriginPolicy"/> on the visitor chat page, the public
/// visitor API, and the chat hub. Register with <see cref="LiveChatEmbedOriginApplicationBuilderExtensions.UseLiveChatEmbedOriginEnforcement"/>
/// after forwarded headers and before CORS.
/// </summary>
public class LiveChatEmbedOriginMiddleware
{
    private readonly RequestDelegate _next;

    public LiveChatEmbedOriginMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value;
        var cancellationToken = context.RequestAborted;

        if (LiveChatEmbedOriginPolicy.IsVisitorChatPage(path))
        {
            LiveChatEmbeddingSiteCapture.Apply(context, context.RequestServices.GetService<LiveChatEmbeddingSiteContext>());
            await ApplyFrameAncestorsAsync(context, cancellationToken);
            await _next(context);
            return;
        }

        if (!LiveChatEmbedOriginPolicy.IsVisitorApi(path) && !LiveChatEmbedOriginPolicy.IsChatHub(path))
        {
            await _next(context);
            return;
        }

        LiveChatEmbeddingSiteCapture.Apply(context, context.RequestServices.GetService<LiveChatEmbeddingSiteContext>());
        var (embedToken, chatSessionId) = await LiveChatEmbedOriginRequestReader.ReadAsync(context.Request, cancellationToken);
        var match = await ResolveInboxMatchAsync(context, embedToken, chatSessionId, cancellationToken);
        var allowedOrigins = match?.AllowedOrigins;
        var requestOrigin = context.Request.Headers.Origin.ToString();
        var hostOrigin = BuildHostOrigin(context.Request);
        var tenantHosts = await ResolveTenantHostsAsync(context, match, cancellationToken);

        if (match != null && await RejectBindingAsync(context, embedToken, match, tenantHosts, requestOrigin, hostOrigin, cancellationToken))
        {
            return;
        }

        if (!LiveChatEmbedOriginPolicy.IsCallerAllowed(allowedOrigins, requestOrigin, hostOrigin) &&
            !OriginIsTenantHost(requestOrigin, tenantHosts))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsync("Origin is not allowed for this inbox.", cancellationToken);
            return;
        }

        if (LiveChatEmbedOriginPolicy.IsCrossOrigin(requestOrigin, hostOrigin))
        {
            var normalizedOrigin = LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(requestOrigin)!;
            if (HttpMethods.IsOptions(context.Request.Method))
            {
                WritePreflight(context, normalizedOrigin);
                return;
            }

            AddAllowOriginIfMissing(context.Response, normalizedOrigin);
            context.Response.OnStarting(() =>
            {
                AddAllowOriginIfMissing(context.Response, normalizedOrigin);
                return Task.CompletedTask;
            });
        }

        await _next(context);
    }

    private static async Task ApplyFrameAncestorsAsync(HttpContext context, CancellationToken cancellationToken)
    {
        var embedToken = LiveChatEmbedOriginRequestReader.ReadQueryOrHeader(context.Request);
        var match = await ResolveInboxMatchAsync(context, embedToken, chatSessionId: null, cancellationToken);
        var allowedOrigins = match?.AllowedOrigins;
        var publicOrigins = await ResolvePublicFrameOriginsAsync(context, match, cancellationToken);
        var directive = LiveChatEmbedOriginPolicy.BuildFrameAncestorsDirective(
            publicOrigins.Concat(allowedOrigins ?? Array.Empty<string>()));
        ApplyFrameAncestors(context.Response, directive);
        context.Response.OnStarting(() =>
        {
            ApplyFrameAncestors(context.Response, directive);
            return Task.CompletedTask;
        });
    }

    private static void ApplyFrameAncestors(HttpResponse response, string directive)
    {
        response.Headers.Remove(HeaderNames.XFrameOptions);
        var existing = response.Headers.ContentSecurityPolicy.ToString();
        response.Headers.ContentSecurityPolicy =
            LiveChatEmbedOriginPolicy.MergeFrameAncestors(existing, directive);
    }

    /// <summary>
    /// The public host, plus verified tenant and CMS domains from <see cref="ILiveChatPublicFrameOriginSource"/>.
    /// OpenIddict redirect and post-logout URIs are OAuth callback URLs (often a path such as
    /// <c>/signin-oidc</c>). They are not sites that frame the visitor chat, so they are not
    /// frame-ancestors. The PublicHost root URL is kept because it is the public host itself
    /// when <c>App:PublicHostUrl</c> is unset. Verified domains come from the tenant and CMS
    /// stores, not from the OpenIddict client configuration. A wildcard never survives normalization.
    /// </summary>
    private static async Task<bool> RejectBindingAsync(
        HttpContext context,
        string? embedToken,
        LiveChatEmbedInboxMatch match,
        IReadOnlyList<string> tenantHosts,
        string? requestOrigin,
        string hostOrigin,
        CancellationToken cancellationToken)
    {
        var console = LiveChatEmbeddingSiteCapture.ConsoleOrigin(context) ?? hostOrigin;
        var embedding = LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(requestOrigin);
        var hostAllowed = LiveChatEmbedBinding.RequestHostIsConsoleOrTenantHost(hostOrigin, console, tenantHosts);
        var currentTenant = context.RequestServices.GetService<Volo.Abp.MultiTenancy.ICurrentTenant>();
        var reason = LiveChatEmbedBinding.Reject(
            currentTenant?.Id,
            match.TenantId,
            embedding,
            console,
            match.AllowedOrigins,
            tenantHosts,
            hostAllowed);
        if (reason == null)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(embedToken))
        {
            var fingerprint = LiveChatEmbedRejectionLog.Fingerprint(embedToken);
            if (LiveChatEmbedRejectionLog.TryBegin(fingerprint))
            {
                var logger = context.RequestServices.GetService<Microsoft.Extensions.Logging.ILoggerFactory>()
                    ?.CreateLogger<LiveChatEmbedOriginMiddleware>();
                logger?.LogWarning(
                    "LiveChat embed rejected. Reason={Reason} TokenFingerprint={TokenFingerprint} InboxTenantId={InboxTenantId} RequestTenantId={RequestTenantId} EmbeddingHost={EmbeddingHost}",
                    reason,
                    fingerprint,
                    match.TenantId,
                    currentTenant?.Id,
                    LiveChatEmbedRejectionLog.HostOnly(embedding));
            }
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsync("Origin is not allowed for this inbox.", cancellationToken);
        return true;
    }

    private static bool OriginIsTenantHost(string? requestOrigin, IReadOnlyList<string> tenantHosts)
    {
        var normalized = LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(requestOrigin);
        if (normalized == null)
        {
            return false;
        }

        foreach (var host in tenantHosts)
        {
            var tenantHost = LiveChatEmbedOriginPolicy.TryNormalizeHttpOrigin(host);
            if (tenantHost != null && string.Equals(normalized, tenantHost, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<IReadOnlyList<string>> ResolveTenantHostsAsync(
        HttpContext context,
        LiveChatEmbedInboxMatch? match,
        CancellationToken cancellationToken)
    {
        if (match == null)
        {
            return Array.Empty<string>();
        }

        var source = context.RequestServices.GetService<ILiveChatPublicFrameOriginSource>();
        if (source == null)
        {
            return Array.Empty<string>();
        }

        try
        {
            return await source.GetOriginsAsync(match.TenantId, cancellationToken);
        }
        catch (Exception)
        {
            return Array.Empty<string>();
        }
    }

    private static async Task<IReadOnlyList<string>> ResolvePublicFrameOriginsAsync(
        HttpContext context,
        LiveChatEmbedInboxMatch? match,
        CancellationToken cancellationToken)
    {
        var configuration = context.RequestServices.GetService<IConfiguration>();
        var template = configuration?["App:PublicHostUrl"];
        if (string.IsNullOrWhiteSpace(template))
        {
            template = configuration?["OpenIddict:Applications:SufiPlatform_PublicHost:RootUrl"];
        }

        var origins = new List<string>();
        AddConfigured(origins, configuration, template);
        var source = context.RequestServices.GetService<ILiveChatPublicFrameOriginSource>();
        if (source == null)
        {
            return origins;
        }

        if (match == null)
        {
            return origins;
        }

        try
        {
            foreach (var origin in await source.GetOriginsAsync(match.TenantId, cancellationToken))
            {
                var normalized = LiveChatEmbedOriginPolicy.ToFrameAncestorOrigin(origin, template);
                if (normalized != null)
                {
                    origins.Add(normalized);
                }
            }
        }
        catch (Exception)
        {
            // The chat page still frames from the configured public-host URL.
        }

        return origins;
    }

    private static void AddConfigured(List<string> origins, IConfiguration? configuration, string? template)
    {
        if (configuration == null)
        {
            return;
        }

        AddOrigin(origins, configuration["App:PublicHostUrl"], template);
        AddOrigin(origins, configuration["OpenIddict:Applications:SufiPlatform_PublicHost:RootUrl"], template);
    }

    private static void AddOrigin(List<string> origins, string? value, string? template)
    {
        var origin = LiveChatEmbedOriginPolicy.ToFrameAncestorOrigin(value, template);
        if (origin != null)
        {
            origins.Add(origin);
        }
    }

    /// <summary>
    /// Unknown token and unknown session use an empty list (host only), the same default as a known empty list.
    /// </summary>
    private static async Task<LiveChatEmbedInboxMatch?> ResolveInboxMatchAsync(
        HttpContext context,
        string? embedToken,
        Guid? chatSessionId,
        CancellationToken cancellationToken)
    {
        var source = context.RequestServices.GetService<ILiveChatEmbedOriginSource>();
        if (source is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(embedToken))
        {
            return await source.FindInboxByEmbedTokenAsync(embedToken, cancellationToken);
        }

        if (chatSessionId.HasValue)
        {
            return await source.FindInboxByChatSessionIdAsync(chatSessionId.Value, cancellationToken);
        }

        return null;
    }

    private static string BuildHostOrigin(HttpRequest request)
        => $"{request.Scheme}://{request.Host.Value}";

    private static void WritePreflight(HttpContext context, string normalizedOrigin)
    {
        context.Response.StatusCode = StatusCodes.Status204NoContent;
        AddAllowOriginIfMissing(context.Response, normalizedOrigin);
        var method = context.Request.Headers.AccessControlRequestMethod.ToString();
        context.Response.Headers.AccessControlAllowMethods = string.IsNullOrWhiteSpace(method) || HasLineBreak(method)
            ? "GET, POST, OPTIONS"
            : method;

        var requestedHeaders = context.Request.Headers.AccessControlRequestHeaders.ToString();
        context.Response.Headers.AccessControlAllowHeaders = string.IsNullOrWhiteSpace(requestedHeaders) || HasLineBreak(requestedHeaders)
            ? "Content-Type, Authorization, " + LiveChatEmbedOriginPolicy.EmbedTokenHeaderName
            : requestedHeaders;
    }

    private static void AddAllowOriginIfMissing(HttpResponse response, string normalizedOrigin)
    {
        if (response.Headers.ContainsKey(HeaderNames.AccessControlAllowOrigin))
        {
            return;
        }

        response.Headers.AccessControlAllowOrigin = normalizedOrigin;
        response.Headers.AccessControlAllowCredentials = "true";
        var vary = response.Headers.Vary.ToString();
        if (string.IsNullOrEmpty(vary))
        {
            response.Headers.Vary = "Origin";
        }
        else if (vary.IndexOf("Origin", StringComparison.OrdinalIgnoreCase) < 0 && !HasLineBreak(vary))
        {
            response.Headers.Append(HeaderNames.Vary, "Origin");
        }
    }

    private static bool HasLineBreak(string value)
        => value.IndexOfAny(new[] { '\r', '\n' }) >= 0;
}
