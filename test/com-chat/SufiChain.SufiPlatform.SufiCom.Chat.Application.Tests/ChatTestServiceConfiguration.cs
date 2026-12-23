using System.Linq.Expressions;

using Microsoft.Extensions.DependencyInjection;

using Microsoft.Extensions.DependencyInjection.Extensions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using SufiChain.SufiPlatform.SufiCom.Application.Connections;

using SufiChain.SufiPlatform.SufiCom.BusinessChannels;

using SufiChain.SufiPlatform.SufiCom.Connections;

using Volo.Abp.Domain.Repositories;

using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Chat.Configuration;
using SufiChain.SufiPlatform.SufiCom.Chat.Data;

using SufiChain.SufiPlatform.SufiCom.Chat.Contacts;

using SufiChain.SufiPlatform.SufiCom.Chat.Supports;

using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

using SufiChain.SufiPlatform.SufiAI;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using Volo.Abp.Domain.Entities;

using SufiChain.SufiPlatform.Features;

using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.FileManager.FileStructures;

using SufiChain.SufiPlatform.Identity;

using SufiChain.SufiPlatform.Identity.Integration;

using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

using Volo.Abp.Modularity;



namespace SufiChain.SufiPlatform.SufiCom.Chat;



public static class ChatTestServiceConfiguration

{

    public static void ConfigureTestServices(ServiceConfigurationContext context)

    {

        // Chat sessions read channel names. These fixtures do not host the SufiCom database,
        // so an empty channel store keeps the repository that #644 added resolvable.
        context.Services.Replace(ServiceDescriptor.Singleton(EmptyRepository<Channel>()));
        // Assistant turns activate the hooshvare orchestrator. The chat fixtures do not host its database.
        context.Services.Replace(ServiceDescriptor.Singleton(EmptyRepository<AgentRun>()));
        context.Services.Replace(ServiceDescriptor.Singleton(EmptyRepository<AgentHooshvareAddition>()));
        context.Services.Replace(ServiceDescriptor.Singleton(EmptyRepository<ChatAgentProfile>()));
        context.Services.Replace(ServiceDescriptor.Singleton(EmptyRepository<ChatAgentSkill>()));
        context.Services.Replace(ServiceDescriptor.Singleton(EmptyRepository<ChatAgentRoutine>()));
        context.Services.Replace(ServiceDescriptor.Singleton(EmptyRepository<ChatAgentDeskBinding>()));
        context.Services.Replace(ServiceDescriptor.Singleton(EmptyRepository<ChatAgentCalendarLink>()));
        context.Services.Replace(ServiceDescriptor.Singleton(Substitute.For<IHooshvareDefinitionRepository>()));
        context.Services.Replace(ServiceDescriptor.Singleton(EmptyQuestionCards()));
        context.Services.Replace(ServiceDescriptor.Singleton(EmptyToolRegistry()));
        context.Services.Replace(ServiceDescriptor.Transient<ChatAttachmentStructureEnsurer, SkippingChatAttachmentStructureEnsurer>());

        context.Services.AddSingleton<RecordingChatRealtimeNotifier>();
        context.Services.Replace(ServiceDescriptor.Singleton<IChatRealtimeNotifier>(sp =>
            sp.GetRequiredService<RecordingChatRealtimeNotifier>()));

        context.Services.AddSingleton<ConfigurableFeatureChecker>();

        context.Services.AddSingleton<IFeatureChecker>(sp => sp.GetRequiredService<ConfigurableFeatureChecker>());



        context.Services.AddSingleton<ConfigurableChatAiWorkspaceProvider>();

        context.Services.AddSingleton<IChatAiWorkspaceProvider>(sp =>

            sp.GetRequiredService<ConfigurableChatAiWorkspaceProvider>());



        context.Services.Replace(ServiceDescriptor.Transient<IChatAssistantWorkspaceResolver, DefaultChatAssistantWorkspaceResolver>());



        context.Services.AddSingleton<TestHooshvareCatalogAppService>();

        context.Services.Replace(ServiceDescriptor.Singleton<IHooshvareCatalogAppService>(sp =>

            sp.GetRequiredService<TestHooshvareCatalogAppService>()));

        context.Services.Replace(ServiceDescriptor.Transient<IPlatformHooshvareResolver, TestPlatformHooshvareResolver>());

        context.Services.AddSingleton<TestHooshvareRuntimeAppService>();
        context.Services.Replace(ServiceDescriptor.Singleton<IHooshvareRuntimeAppService>(sp =>
            sp.GetRequiredService<TestHooshvareRuntimeAppService>()));
        // Chat.Application references Hooshvare.Application, but the chat test host does not
        // load that module, so conventional registration never adds these services.
        context.Services.TryAddSingleton<IHooshvareTurnProgressAccessor, HooshvareTurnProgressAccessor>();
        context.Services.TryAddTransient<HooshvareChatSessionTitleService>();
        context.Services.TryAddTransient<HooshvareAvailabilityChecker>();
        context.Services.TryAddTransient<ChatAgentDecisionPreflight>();
        context.Services.TryAddTransient<ChatAgentOrchestratorAppService>();
        context.Services.TryAddSingleton(_ => Substitute.For<IHooshvareWorkspaceResolver>());
        context.Services.TryAddSingleton(_ => Substitute.For<IAgentMemoryAppService>());

        context.Services.AddSingleton<TestSufiAIWorkspaceCatalog>();
        context.Services.Replace(ServiceDescriptor.Singleton<ISufiAIWorkspaceCatalog>(sp =>
            sp.GetRequiredService<TestSufiAIWorkspaceCatalog>()));



        context.Services.Replace(ServiceDescriptor.Singleton<ISufiAIAudioService>(_ =>

            Substitute.For<ISufiAIAudioService>()));



        context.Services.AddSingleton<TestChatUsageWalletResolver>();

        context.Services.Replace(ServiceDescriptor.Singleton<IChatUsageWalletResolver>(sp =>

            sp.GetRequiredService<TestChatUsageWalletResolver>()));



        context.Services.AddSingleton<TestChatContactProvider>();

        context.Services.AddSingleton<IChatContactProvider>(sp => sp.GetRequiredService<TestChatContactProvider>());



        context.Services.AddSingleton(_ => Substitute.For<IFileStorageIntegrationService>());
        context.Services.AddSingleton(_ => Substitute.For<IFileStorageTrustedService>());

        var roleRepository = Substitute.For<IIdentityRoleRepository>();

        roleRepository.GetListAsync().Returns(new List<IdentityRole>());

        roleRepository

            .GetListAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())

            .Returns(new List<IdentityRole>());

        context.Services.Replace(ServiceDescriptor.Singleton<IIdentityRoleRepository>(roleRepository));
        // The chat host loads the Identity domain without its persistence; IdentityUserManager
        // needs these repositories to activate. Chat display names come from TestIdentityUserIntegrationService.
        context.Services.Replace(ServiceDescriptor.Singleton(_ => Substitute.For<IIdentityUserRepository>()));
        context.Services.Replace(ServiceDescriptor.Singleton(_ => Substitute.For<IOrganizationUnitRepository>()));
        context.Services.Replace(ServiceDescriptor.Singleton(_ => Substitute.For<IIdentityLinkUserRepository>()));

        context.Services.AddSingleton<TestIdentityUserIntegrationService>();
        context.Services.Replace(ServiceDescriptor.Singleton<IIdentityUserIntegrationService>(sp =>
            sp.GetRequiredService<TestIdentityUserIntegrationService>()));



        // Telegram user-channel connector activation: the Chat test host does not include the

        // SufiCom EF/MongoDB stack, so provide a no-op ITelegramConnectionRepository so the

        // connector registers cleanly. Outbound dispatch is covered by dedicated unit tests.

        context.Services.AddSingleton(_ => Substitute.For<ITelegramConnectionRepository>());
        context.Services.AddSingleton<ITelegramRateLimiter>(_ =>
        {
            var rateLimiter = Substitute.For<ITelegramRateLimiter>();
            rateLimiter
                .CheckAsync(Arg.Any<TelegramConnection>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(SufiChain.SufiPlatform.SufiCom.Configuration.TelegramRateLimitDecision.Allow());
            return rateLimiter;
        });

        context.Services.AddSingleton<ITelegramForeignGateway>(_ =>

            new FakeTelegramForeignGateway(NullLogger<FakeTelegramForeignGateway>.Instance));



        context.Services.AddSingleton<ConfigurableAiService>();

        context.Services.Replace(ServiceDescriptor.Singleton<ISufiAIChatService>(sp =>

            sp.GetRequiredService<ConfigurableAiService>()));

    }

    private static IChatQuestionCardRepository EmptyQuestionCards()
    {
        var cards = Substitute.For<IChatQuestionCardRepository>();
        cards.GetListBySessionAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([]);
        return cards;
    }

    private static IMCPToolRegistry EmptyToolRegistry()
    {
        var tools = Substitute.For<IMCPToolRegistry>();
        tools.GetInternalToolsAsync(Arg.Any<CancellationToken>()).Returns([]);
        tools.GetCatalogAsync(Arg.Any<CancellationToken>()).Returns([]);
        tools.ResolveAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new MCPToolResolutionResult());
        return tools;
    }

    private static IRepository<TEntity, Guid> EmptyRepository<TEntity>()
        where TEntity : class, IEntity<Guid>
    {
        var repository = Substitute.For<IRepository<TEntity, Guid>>();
        repository
            .FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TEntity>(null!));
        repository
            .GetListAsync(Arg.Any<Expression<Func<TEntity, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new List<TEntity>()));
        return repository;
    }

}

/// <summary>
/// Chat application fixtures do not host the FileManager database. Upload tests still
/// resolve the ensurer, and this stand-in keeps that resolve from opening a second store.
/// </summary>
internal sealed class SkippingChatAttachmentStructureEnsurer : ChatAttachmentStructureEnsurer
{
    public SkippingChatAttachmentStructureEnsurer()
        : base(
            Substitute.For<IFileStructureRepository>(),
            Substitute.For<IGuidGenerator>(),
            Options.Create(new ChatOptions()),
            Options.Create(new FileManagerOptions()),
            NullLogger<ChatAttachmentStructureEnsurer>.Instance)
    {
    }

    public override Task EnsureAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}

