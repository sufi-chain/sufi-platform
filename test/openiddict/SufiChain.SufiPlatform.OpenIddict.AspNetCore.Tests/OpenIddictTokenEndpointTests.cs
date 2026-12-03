using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OpenIddict.Server;
using Shouldly;
using SufiChain.SufiPlatform.OpenIddict;
using Xunit;

namespace SufiChain.SufiPlatform.OpenIddict.Tests;

public class OpenIddictTokenEndpointTests
{
    [Fact]
    public void Server_exposes_the_revocation_endpoint_and_keeps_rolling_refresh_tokens()
    {
        var services = new ServiceCollection();
        services.AddOpenIddict().AddServer(builder =>
        {
            OpenIddictServerConfigurator.ApplyEndpointsAndFlows(builder);
            builder.AddEphemeralEncryptionKey().AddEphemeralSigningKey();
        });
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<OpenIddictServerOptions>>().Value;

        options.RevocationEndpointUris.Count.ShouldBe(1);
        options.RevocationEndpointUris.Single().OriginalString.ShouldBe(OpenIddictServerConfigurator.RevocationEndpoint);
        OpenIddictServerConfigurator.RevocationEndpoint.ShouldBe("connect/revocation");
        options.DisableRollingRefreshTokens.ShouldBeFalse();
        options.DisableTokenStorage.ShouldBeFalse();
        AuthorizationCodeLoginIsConsistent();
    }

    private static void AuthorizationCodeLoginIsConsistent()
    {
        var login = File.ReadAllText(FindRepoFile(
            "sufi-platform/framework/SufiChain.SufiPlatform.CLI.Core/Auth/AuthorizationCodeLogin.cs"));
        login.ShouldContain("RevocationPath = \"/connect/revocation\"");
        var module = File.ReadAllText(FindRepoFile(
            "sufi-platform/modules/openiddict/src/SufiChain.SufiPlatform.OpenIddict.AspNetCore/SufiOpenIddictAspNetCoreModule.cs"));
        module.ShouldContain("OpenIddictServerConfigurator.ApplyEndpointsAndFlows");
        module.ShouldNotContain("connect/revocat");
    }

    private static string FindRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }

    [Fact]
    public async Task Token_endpoint_limits_each_client_ip_and_client_id()
    {
        await using var app = await StartAsync(permitLimit: 2);
        using var client = Client(app);

        (await PostAsync(client, "10.1.0.1", "SufiPlatform_CLI")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PostAsync(client, "10.1.0.1", "SufiPlatform_CLI")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PostAsync(client, "10.1.0.1", "SufiPlatform_CLI")).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await PostAsync(client, "10.1.0.1", "other-client")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PostAsync(client, "10.1.0.2", "SufiPlatform_CLI")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Token_rate_limit_can_be_turned_off()
    {
        await using var app = await StartAsync(permitLimit: 1, enabled: false);
        using var client = Client(app);

        (await PostAsync(client, "10.2.0.1", "SufiPlatform_CLI")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PostAsync(client, "10.2.0.1", "SufiPlatform_CLI")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static async Task<WebApplication> StartAsync(int permitLimit, bool enabled = true)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development,
            ApplicationName = typeof(OpenIddictTokenEndpointTests).Assembly.GetName().Name
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["OpenIddict:TokenRateLimit:Enabled"] = enabled ? "true" : "false",
            ["OpenIddict:TokenRateLimit:PermitLimit"] = permitLimit.ToString(),
            ["OpenIddict:TokenRateLimit:WindowSeconds"] = "60"
        });
        builder.Services.AddOpenIddictTokenRateLimiter(builder.Configuration);
        builder.Services.AddRouting();
        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            if (context.Request.Headers.TryGetValue("X-Test-Peer", out var peer) &&
                IPAddress.TryParse(peer.ToString(), out var address))
            {
                context.Connection.RemoteIpAddress = address;
            }

            await next(context);
        });
        app.UseRateLimiter();
        app.MapPost("/connect/token", () => Results.Ok())
            .RequireRateLimiting(OpenIddictTokenRateLimiter.PolicyName);
        await app.StartAsync();
        return app;
    }

    private static HttpClient Client(WebApplication app) =>
        new() { BaseAddress = new Uri(app.Urls.Single()) };

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string peer, string clientId)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/connect/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = clientId,
                ["grant_type"] = "authorization_code"
            })
        };
        request.Headers.TryAddWithoutValidation("X-Test-Peer", peer);
        return client.SendAsync(request);
    }
}
