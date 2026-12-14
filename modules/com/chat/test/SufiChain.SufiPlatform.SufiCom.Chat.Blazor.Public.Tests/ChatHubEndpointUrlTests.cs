using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatHubEndpointUrlTests
{
    [Fact]
    public void Server_process_uses_http_loopback_instead_of_the_public_site()
    {
        var publicUri = new Uri("https://stage.console.sufichain.com/signalr-hubs/chat");
        var hubUrl = ChatHubEndpointUrl.Resolve(
            publicUri,
            internalBaseUrl: null,
            serverAddresses: ["https://localhost:443", "http://[::]:8080"],
            useLoopback: true);

        Assert.Equal("http://127.0.0.1:8080/signalr-hubs/chat", hubUrl);
    }

    [Fact]
    public void Browser_client_keeps_the_public_site_url()
    {
        var publicUri = new Uri("https://stage.console.sufichain.com/signalr-hubs/chat");
        var hubUrl = ChatHubEndpointUrl.Resolve(
            publicUri,
            internalBaseUrl: null,
            serverAddresses: ["http://127.0.0.1:8080"],
            useLoopback: false);

        Assert.Equal(publicUri.AbsoluteUri, hubUrl);
    }

    [Fact]
    public void Configured_internal_base_url_wins_over_listen_addresses()
    {
        var hubUrl = ChatHubEndpointUrl.Resolve(
            new Uri("https://stage.console.sufichain.com/signalr-hubs/chat"),
            internalBaseUrl: "http://127.0.0.1:8080/",
            serverAddresses: ["https://127.0.0.1:443"],
            useLoopback: true);

        Assert.Equal("http://127.0.0.1:8080/signalr-hubs/chat", hubUrl);
    }

    [Fact]
    public void Missing_listen_address_keeps_the_public_url_for_the_caller_to_log()
    {
        var publicUri = new Uri("https://stage.console.sufichain.com/signalr-hubs/chat");
        var hubUrl = ChatHubEndpointUrl.Resolve(publicUri, null, serverAddresses: null, useLoopback: true);

        Assert.Equal(publicUri.AbsoluteUri, hubUrl);
    }

    [Fact]
    public void Loopback_hub_keeps_the_circuit_tenant_on_the_query()
    {
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var hubUrl = ChatHubEndpointUrl.Resolve(
            new Uri("https://stage.console.sufichain.com/signalr-hubs/chat"),
            internalBaseUrl: null,
            serverAddresses: ["http://[::]:8080"],
            useLoopback: true,
            tenantId: tenantId);

        Assert.Equal("http://127.0.0.1:8080/signalr-hubs/chat?__tenant=11111111111111111111111111111111", hubUrl);
    }

    [Fact]
    public void Missing_tenant_does_not_add_a_query()
    {
        var hubUrl = ChatHubEndpointUrl.Resolve(
            new Uri("https://stage.console.sufichain.com/signalr-hubs/chat"),
            internalBaseUrl: null,
            serverAddresses: ["http://127.0.0.1:8080"],
            useLoopback: true);

        Assert.Equal("http://127.0.0.1:8080/signalr-hubs/chat", hubUrl);
    }
}
