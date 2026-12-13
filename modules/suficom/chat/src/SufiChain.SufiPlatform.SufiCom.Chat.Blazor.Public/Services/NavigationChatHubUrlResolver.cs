using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

public class NavigationChatHubUrlResolver : IChatHubUrlResolver, ITransientDependency
{
    public const string DefaultHubPath = "/signalr-hubs/chat";

    protected NavigationManager NavigationManager { get; }

    protected ChatBlazorPublicOptions Options { get; }

    protected IServer? Server { get; }

    protected ILogger<NavigationChatHubUrlResolver> Logger { get; }

    protected ICurrentTenant CurrentTenant { get; }

    public NavigationChatHubUrlResolver(
        NavigationManager navigationManager,
        IOptions<ChatBlazorPublicOptions> options,
        IServiceProvider serviceProvider,
        ILogger<NavigationChatHubUrlResolver> logger,
        ICurrentTenant currentTenant)
    {
        NavigationManager = navigationManager;
        Options = options.Value;
        Server = serviceProvider.GetService<IServer>();
        Logger = logger;
        CurrentTenant = currentTenant;
    }

    public string GetHubUrl()
    {
        var hubPath = string.IsNullOrWhiteSpace(Options.HubPath)
            ? DefaultHubPath
            : Options.HubPath;
        var publicUri = NavigationManager.ToAbsoluteUri(hubPath);
        var useLoopback = !OperatingSystem.IsBrowser();
        var addresses = Server?.Features.Get<IServerAddressesFeature>()?.Addresses;
        var hubUrl = ChatHubEndpointUrl.Resolve(
            publicUri,
            Options.InternalHubBaseUrl,
            addresses,
            useLoopback,
            CurrentTenant.Id);

        if (useLoopback &&
            string.Equals(hubUrl, publicUri.AbsoluteUri, StringComparison.OrdinalIgnoreCase))
        {
            Logger.LogWarning(
                "Chat hub client is using the public site URL {HubUrl}. Set ChatBlazorPublic:InternalHubBaseUrl to an in-process HTTP address so the circuit does not connect through the public proxy.",
                hubUrl);
        }

        return hubUrl;
    }
}
