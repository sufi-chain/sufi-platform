using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.LiveChat;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

public class LiveChatEmbedOriginMiddlewareTests
{
    private const string Host = "https://console.example";
    private const string Partner = "https://partner.example";
    private const string Other = "https://evil.example";

    [Fact]
    public async Task Visitor_api_allows_a_listed_origin()
    {
        var context = CreateContext(
            "/api/public/livechat/inbox",
            origin: Partner,
            query: "?embedToken=token-1",
            allowedOrigins: new[] { Partner });

        var status = await InvokeAsync(context);

        status.ShouldBe(StatusCodes.Status200OK);
        context.Response.Headers.AccessControlAllowOrigin.ToString().ShouldBe(Partner);
    }

    [Fact]
    public async Task Visitor_api_blocks_another_origin()
    {
        var context = CreateContext(
            "/api/public/livechat/session",
            origin: Other,
            method: HttpMethods.Post,
            query: "?embedToken=token-1",
            allowedOrigins: new[] { Partner });

        var status = await InvokeAsync(context);

        status.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task Visitor_api_empty_list_allows_the_host_and_blocks_other_origins()
    {
        var foreign = CreateContext(
            "/api/public/livechat/inbox",
            origin: Other,
            query: "?embedToken=token-1",
            allowedOrigins: Array.Empty<string>());
        var host = CreateContext(
            "/api/public/livechat/inbox",
            origin: Host,
            query: "?embedToken=token-1",
            allowedOrigins: Array.Empty<string>());
        var missing = CreateContext(
            "/api/public/livechat/inbox",
            origin: null,
            query: "?embedToken=token-1",
            allowedOrigins: Array.Empty<string>());

        (await InvokeAsync(foreign)).ShouldBe(StatusCodes.Status403Forbidden);
        (await InvokeAsync(host)).ShouldBe(StatusCodes.Status200OK);
        (await InvokeAsync(missing)).ShouldBe(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Unknown_token_uses_the_empty_list_default()
    {
        var context = CreateContext(
            "/api/public/livechat/inbox",
            origin: Partner,
            query: "?embedToken=missing",
            allowedOrigins: null);

        (await InvokeAsync(context)).ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task Chat_page_sends_frame_ancestors_for_allowed_empty_and_unknown()
    {
        var allowed = CreateContext(
            "/support/chat",
            origin: null,
            query: "?embedToken=token-1",
            allowedOrigins: new[] { Partner });
        var empty = CreateContext(
            "/support/chat",
            origin: null,
            query: "?embedToken=token-1",
            allowedOrigins: Array.Empty<string>());
        var unknown = CreateContext(
            "/support/chat",
            origin: null,
            query: "?embedToken=missing",
            allowedOrigins: null);

        await InvokeAsync(allowed);
        await InvokeAsync(empty);
        await InvokeAsync(unknown);

        allowed.Response.Headers.ContentSecurityPolicy.ToString()
            .ShouldBe("frame-ancestors 'self' https://partner.example");
        empty.Response.Headers.ContentSecurityPolicy.ToString()
            .ShouldBe("frame-ancestors 'self'");
        unknown.Response.Headers.ContentSecurityPolicy.ToString()
            .ShouldBe("frame-ancestors 'self'");
    }

    [Fact]
    public async Task Chat_page_allows_the_configured_public_host_and_drops_a_wildcard()
    {
        var context = CreateContext(
            "/support/chat",
            origin: null,
            query: "?embedToken=token-1",
            allowedOrigins: new[] { "*" },
            configuration: new Dictionary<string, string?>
            {
                ["App:PublicHostUrl"] = "https://public.offline.test:18443",
                ["OpenIddict:Applications:SufiPlatform_PublicHost:RootUrl"] = "https://public.offline.test:18443",
                ["OpenIddict:Applications:SufiPlatform_PublicHost:RedirectUris:0"] = "https://sufichain.com/signin-oidc",
                ["OpenIddict:Applications:SufiPlatform_PublicHost:PostLogoutRedirectUris:0"] = "https://logout.example/signout-callback-oidc",
                ["OpenIddict:Applications:SufiPlatform_PublicHost:VerifiedDomains:0"] = "configured.example"
            },
            publicOrigins: new[] { "https://customer.example:18443" });
        context.Response.Headers[HeaderNames.XFrameOptions] = "SAMEORIGIN";

        await InvokeAsync(context);

        var directive = context.Response.Headers.ContentSecurityPolicy.ToString();
        directive.ShouldBe("frame-ancestors 'self' https://public.offline.test:18443 https://customer.example:18443");
        directive.ShouldNotContain("sufichain.com");
        directive.ShouldNotContain("logout.example");
        directive.ShouldNotContain("configured.example");
        directive.ShouldNotContain("*");
        context.Response.Headers.ContainsKey(HeaderNames.XFrameOptions).ShouldBeFalse();
    }

    [Fact]
    public async Task FrameAncestors_ListsOnlyInboxTenantHosts()
    {
        var tenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var tenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var known = CreateContext(
            "/support/chat",
            origin: null,
            query: "?embedToken=token-1",
            allowedOrigins: new[] { "https://sufichain.example" },
            configuration: new Dictionary<string, string?>
            {
                ["App:PublicHostUrl"] = "https://public.example"
            },
            inboxTenantId: tenantA,
            publicOriginsByTenant: new Dictionary<Guid, IReadOnlyList<string>>
            {
                [tenantA] = new[] { "https://tenant-a.example" },
                [tenantB] = new[] { "https://tenant-b.example" }
            });
        var unknown = CreateContext(
            "/support/chat",
            origin: null,
            query: "?embedToken=missing",
            allowedOrigins: null,
            configuration: new Dictionary<string, string?>
            {
                ["App:PublicHostUrl"] = "https://public.example"
            },
            publicOriginsByTenant: new Dictionary<Guid, IReadOnlyList<string>>
            {
                [tenantB] = new[] { "https://tenant-b.example" }
            });

        await InvokeAsync(known);
        await InvokeAsync(unknown);

        var knownHeader = known.Response.Headers.ContentSecurityPolicy.ToString();
        knownHeader.ShouldContain("https://tenant-a.example");
        knownHeader.ShouldContain("https://public.example");
        knownHeader.ShouldContain("https://sufichain.example");
        knownHeader.ShouldNotContain("tenant-b.example");
        unknown.Response.Headers.ContentSecurityPolicy.ToString()
            .ShouldBe("frame-ancestors 'self' https://public.example");
    }

    [Fact]
    public async Task TenantPublicHost_OnApi_IsAccepted_AndForeignOriginStaysForbidden()
    {
        var tenant = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var accepted = CreateContext(
            "/api/public/livechat/inbox",
            origin: "https://custom.example",
            query: "?embedToken=token-1",
            allowedOrigins: Array.Empty<string>(),
            inboxTenantId: tenant,
            publicOriginsByTenant: new Dictionary<Guid, IReadOnlyList<string>>
            {
                [tenant] = new[] { "https://custom.example" }
            });
        var blocked = CreateContext(
            "/api/public/livechat/session",
            origin: Other,
            method: HttpMethods.Post,
            query: "?embedToken=token-1",
            allowedOrigins: Array.Empty<string>(),
            inboxTenantId: tenant,
            publicOriginsByTenant: new Dictionary<Guid, IReadOnlyList<string>>
            {
                [tenant] = new[] { "https://custom.example" }
            });

        (await InvokeAsync(accepted)).ShouldBe(StatusCodes.Status200OK);
        (await InvokeAsync(blocked)).ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task Chat_hub_blocks_a_foreign_origin_unless_the_inbox_allows_it()
    {
        var blocked = CreateContext(
            "/signalr-hubs/chat/negotiate",
            origin: Other,
            method: HttpMethods.Post,
            allowedOrigins: new[] { Partner });
        var allowed = CreateContext(
            "/signalr-hubs/chat/negotiate",
            origin: Partner,
            method: HttpMethods.Post,
            query: "?embedToken=token-1",
            allowedOrigins: new[] { Partner });
        var sameHost = CreateContext(
            "/signalr-hubs/chat/negotiate",
            origin: Host,
            method: HttpMethods.Post,
            allowedOrigins: Array.Empty<string>());

        (await InvokeAsync(blocked)).ShouldBe(StatusCodes.Status403Forbidden);
        (await InvokeAsync(allowed)).ShouldBe(StatusCodes.Status200OK);
        (await InvokeAsync(sameHost)).ShouldBe(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task Message_without_a_token_uses_the_chat_session_allow_list()
    {
        var sessionId = Guid.NewGuid();
        var context = CreateContext(
            "/api/public/livechat/message",
            origin: Partner,
            method: HttpMethods.Post,
            body: "{\"chatSessionId\":\"" + sessionId + "\"}",
            allowedOrigins: new[] { Partner });

        (await InvokeAsync(context)).ShouldBe(StatusCodes.Status200OK);
        var body = await ReadBodyAsync(context);
        body.ShouldContain(sessionId.ToString());
    }

    [Fact]
    public async Task Allowed_cross_origin_preflight_returns_the_partner_origin()
    {
        var context = CreateContext(
            "/api/public/livechat/session",
            origin: Partner,
            method: HttpMethods.Options,
            query: "?embedToken=token-1",
            allowedOrigins: new[] { Partner });
        context.Request.Headers.AccessControlRequestMethod = "POST";

        var status = await InvokeAsync(context);

        status.ShouldBe(StatusCodes.Status204NoContent);
        context.Response.Headers.AccessControlAllowOrigin.ToString().ShouldBe(Partner);
    }

    private static async Task<int> InvokeAsync(HttpContext context)
    {
        var middleware = new LiveChatEmbedOriginMiddleware(async httpContext =>
        {
            httpContext.Response.StatusCode = StatusCodes.Status200OK;
            if (httpContext.Request.Body.CanSeek)
            {
                using var reader = new StreamReader(httpContext.Request.Body, Encoding.UTF8, leaveOpen: true);
                var body = await reader.ReadToEndAsync();
                await httpContext.Response.WriteAsync(body);
            }
            else
            {
                await httpContext.Response.StartAsync();
            }
        });

        await middleware.InvokeAsync(context);
        return context.Response.StatusCode;
    }

    private static DefaultHttpContext CreateContext(
        string path,
        string? origin,
        string? query = null,
        string method = "GET",
        string? body = null,
        IReadOnlyList<string>? allowedOrigins = null,
        Dictionary<string, string?>? configuration = null,
        IReadOnlyList<string>? publicOrigins = null,
        Guid? inboxTenantId = null,
        IReadOnlyDictionary<Guid, IReadOnlyList<string>>? publicOriginsByTenant = null)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("console.example");
        context.Request.Method = method;
        context.Request.Path = path;
        if (!string.IsNullOrEmpty(query))
        {
            context.Request.QueryString = new QueryString(query);
        }

        if (!string.IsNullOrEmpty(origin))
        {
            context.Request.Headers.Origin = origin;
        }

        if (body is not null)
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            context.Request.Body = new MemoryStream(bytes);
            context.Request.ContentType = "application/json";
            context.Request.ContentLength = bytes.Length;
        }

        context.Response.Body = new MemoryStream();
        var services = new ServiceCollection();
        services.AddSingleton<ILiveChatEmbedOriginSource>(new FakeOriginSource(allowedOrigins, inboxTenantId));
        if (publicOrigins != null || publicOriginsByTenant != null)
        {
            services.AddSingleton<ILiveChatPublicFrameOriginSource>(
                new FakePublicOriginSource(publicOrigins ?? Array.Empty<string>(), publicOriginsByTenant));
        }
        if (configuration != null)
        {
            services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(configuration).Build());
        }

        context.RequestServices = services.BuildServiceProvider();
        return context;
    }

    private static async Task<string> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body, Encoding.UTF8, leaveOpen: true);
        return await reader.ReadToEndAsync();
    }

    private sealed class FakeOriginSource : ILiveChatEmbedOriginSource
    {
        private readonly IReadOnlyList<string>? _allowedOrigins;

        public FakeOriginSource(IReadOnlyList<string>? allowedOrigins, Guid? tenantId = null)
        {
            _allowedOrigins = allowedOrigins;
            _tenantId = tenantId;
        }

        public Task<IReadOnlyList<string>?> FindByEmbedTokenAsync(string? embedToken, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(embedToken) || embedToken == "missing")
            {
                return Task.FromResult<IReadOnlyList<string>?>(null);
            }

            return Task.FromResult(_allowedOrigins);
        }

        public Task<IReadOnlyList<string>?> FindByChatSessionIdAsync(Guid chatSessionId, CancellationToken cancellationToken = default)
            => Task.FromResult(_allowedOrigins);

        public Task<LiveChatEmbedInboxMatch?> FindInboxByEmbedTokenAsync(string? embedToken, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(embedToken) || embedToken == "missing")
            {
                return Task.FromResult<LiveChatEmbedInboxMatch?>(null);
            }

            return Task.FromResult<LiveChatEmbedInboxMatch?>(new LiveChatEmbedInboxMatch
            {
                TenantId = _tenantId,
                AllowedOrigins = _allowedOrigins ?? Array.Empty<string>()
            });
        }

        public Task<LiveChatEmbedInboxMatch?> FindInboxByChatSessionIdAsync(Guid chatSessionId, CancellationToken cancellationToken = default)
            => Task.FromResult<LiveChatEmbedInboxMatch?>(_allowedOrigins == null
                ? null
                : new LiveChatEmbedInboxMatch
                {
                    TenantId = _tenantId,
                    AllowedOrigins = _allowedOrigins
                });

        private readonly Guid? _tenantId;
    }

    private sealed class FakePublicOriginSource : ILiveChatPublicFrameOriginSource
    {
        private readonly IReadOnlyList<string> _origins;

        public FakePublicOriginSource(
            IReadOnlyList<string> origins,
            IReadOnlyDictionary<Guid, IReadOnlyList<string>>? byTenant = null)
        {
            _origins = origins;
            _byTenant = byTenant;
        }

        public Task<IReadOnlyList<string>> GetOriginsAsync(Guid? tenantId, CancellationToken cancellationToken = default)
        {
            if (_byTenant != null && tenantId.HasValue && _byTenant.TryGetValue(tenantId.Value, out var origins))
            {
                return Task.FromResult(origins);
            }

            if (_byTenant != null)
            {
                return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
            }

            return Task.FromResult(_origins);
        }

        private readonly IReadOnlyDictionary<Guid, IReadOnlyList<string>>? _byTenant;
    }
}
