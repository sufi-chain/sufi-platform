using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

public class CmsHooshvareConversationFactory : ITransientDependency
{
    private readonly IHooshvareRuntimeAppService? _runtime;
    private readonly ISufiCMSHooshvareResolver _resolver;
    private readonly IHooshvareCatalogAppService? _catalog;
    private readonly IChatComposerCapabilitiesAppService _composerCapabilities;
    private readonly IChatSessionAppService _sessions;
    private readonly IChatMessageAppService _messages;
    private readonly ICmsPendingActionAppService _pendingActions;
    private readonly IChatHubClientService _progressHub;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<CmsHooshvareConversation> _logger;
    private readonly ICmsHooshvareTurnRunner? _turnRunner;

    public CmsHooshvareConversationFactory(
        IHooshvareRuntimeAppService runtime,
        ISufiCMSHooshvareResolver resolver,
        IHooshvareCatalogAppService catalog,
        IChatComposerCapabilitiesAppService composerCapabilities,
        IChatSessionAppService sessions,
        IChatMessageAppService messages,
        ICmsPendingActionAppService pendingActions,
        IChatHubClientService progressHub,
        ICurrentUser currentUser,
        ILogger<CmsHooshvareConversation> logger,
        ICmsHooshvareTurnRunner? turnRunner = null)
    {
        _turnRunner = turnRunner;
        _runtime = runtime;
        _resolver = resolver;
        _catalog = catalog;
        _composerCapabilities = composerCapabilities;
        _sessions = sessions;
        _messages = messages;
        _pendingActions = pendingActions;
        _progressHub = progressHub;
        _currentUser = currentUser;
        _logger = logger;
    }

    public CmsHooshvareConversationFactory(
        ISufiCMSHooshvareResolver resolver,
        IChatComposerCapabilitiesAppService composerCapabilities,
        IChatSessionAppService sessions,
        IChatMessageAppService messages,
        ICmsPendingActionAppService pendingActions,
        IChatHubClientService progressHub,
        ICurrentUser currentUser,
        IServiceProvider serviceProvider,
        ILogger<CmsHooshvareConversation> logger)
    {
        _resolver = resolver;
        _composerCapabilities = composerCapabilities;
        _sessions = sessions;
        _messages = messages;
        _pendingActions = pendingActions;
        _progressHub = progressHub;
        _currentUser = currentUser;
        _logger = logger;
        _runtime = serviceProvider.GetService<IHooshvareRuntimeAppService>();
        _catalog = serviceProvider.GetService<IHooshvareCatalogAppService>();
        _turnRunner = serviceProvider.GetService<ICmsHooshvareTurnRunner>();
    }

    public CmsHooshvareConversation Create(string hooshvareKey) =>
        new(_runtime, _resolver, _catalog, _composerCapabilities, _sessions, _pendingActions, _progressHub, _logger, hooshvareKey, _messages)
        {
            CurrentUserId = _currentUser.Id,
            TurnRunner = _turnRunner
        };
}
