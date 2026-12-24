using Microsoft.AspNetCore.Authorization;

using Microsoft.Extensions.DependencyInjection;

using SufiChain.SufiPlatform.SufiCom.Chat.Settings;

using SufiChain.SufiPlatform.SufiCom.Chat.Hooshvare;

using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;

using SufiChain.SufiPlatform.SufiAI.Features;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.Features;

using Volo.Abp.Settings;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;



namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;



[Authorize(ChatPermissions.Inbox.User)]

public class ChatAssistantAvailabilityAppService : ChatAppService, IChatAssistantAvailabilityAppService

{

    protected new ISettingProvider SettingProvider { get; }

    protected IChatAiWorkspaceProvider WorkspaceProvider { get; }

    protected IHooshvareCatalogAppService? HooshvareCatalogAppService { get; }

    protected new IFeatureChecker FeatureChecker { get; }

    protected IChatInboxAssistantAccessChecker AssistantAccessChecker { get; }



    protected IChatAssistantAvailabilityCache AvailabilityCache { get; }



    public ChatAssistantAvailabilityAppService(

        ISettingProvider settingProvider,

        IChatAiWorkspaceProvider workspaceProvider,

        IHooshvareCatalogAppService hooshvareCatalogAppService,

        IFeatureChecker featureChecker,

        IChatInboxAssistantAccessChecker assistantAccessChecker,

        IChatAssistantAvailabilityCache availabilityCache)

    {

        SettingProvider = settingProvider;

        WorkspaceProvider = workspaceProvider;

        HooshvareCatalogAppService = hooshvareCatalogAppService;

        FeatureChecker = featureChecker;

        AssistantAccessChecker = assistantAccessChecker;

        AvailabilityCache = availabilityCache;

    }



    public ChatAssistantAvailabilityAppService(

        ISettingProvider settingProvider,

        IChatAiWorkspaceProvider workspaceProvider,

        IFeatureChecker featureChecker,

        IChatInboxAssistantAccessChecker assistantAccessChecker,

        IChatAssistantAvailabilityCache availabilityCache,

        IServiceProvider serviceProvider)

    {

        SettingProvider = settingProvider;

        WorkspaceProvider = workspaceProvider;

        FeatureChecker = featureChecker;

        AssistantAccessChecker = assistantAccessChecker;

        AvailabilityCache = availabilityCache;

        HooshvareCatalogAppService = serviceProvider.GetService<IHooshvareCatalogAppService>();

    }



    public virtual Task<ChatAssistantAvailabilityDto> GetAsync()

    {

        return AvailabilityCache.GetOrAddAsync(CurrentTenant.Id, ResolveAsync);

    }



    protected virtual async Task<ChatAssistantAvailabilityDto> ResolveAsync()

    {

        var responseWaitSeconds = ChatAiResponseWait.ResolveSeconds(

            await SettingProvider.GetOrNullAsync(ChatSettingNames.Ai.ResponseWaitSeconds));

        var requiredFeatures = new List<string>

        {

            SufiAIFeatures.Enable,

            SufiAIFeatures.Workspaces,

            SufiAIFeatures.Chat

        };

        var enabledFeatures = new List<string>();



        if (!await SettingProvider.IsTrueAsync(ChatSettingNames.Ai.Enabled))

        {

            return Unavailable("ChatAiDisabled", "Chat:AiUnavailable", requiredFeatures, responseWaitSeconds: responseWaitSeconds);

        }



        foreach (var featureName in requiredFeatures)

        {

            if (!await FeatureChecker.IsEnabledAsync(featureName))

            {

                return Unavailable("AiFeatureDisabled", "Chat:AiUnavailable", requiredFeatures, responseWaitSeconds: responseWaitSeconds);

            }



            enabledFeatures.Add(featureName);

        }



        if (!await WorkspaceProvider.IsIntegrationReadyAsync())

        {

            return Unavailable("AiIntegrationUnavailable", "Chat:AiUnavailable", requiredFeatures, responseWaitSeconds: responseWaitSeconds);

        }



        var assistants = await BuildAssistantPickerOptionsAsync();

        var defaultWorkspaceName = assistants.FirstOrDefault(item => item.IsDefault)?.WorkspaceName

                                   ?? assistants.FirstOrDefault()?.WorkspaceName;



        if (assistants.Count > 0)

        {

            return new ChatAssistantAvailabilityDto

            {

                IsAvailable = true,

                RequiredFeatures = requiredFeatures,

                EnabledFeatures = enabledFeatures,

                DefaultWorkspaceName = defaultWorkspaceName,

                ResponseWaitSeconds = responseWaitSeconds,

                Assistants = assistants

            };

        }



        return Unavailable("NoPublicHooshvares", "Chat:AiUnavailable", requiredFeatures, defaultWorkspaceName, responseWaitSeconds);

    }



    protected virtual async Task<List<ChatAssistantPickerOptionDto>> BuildAssistantPickerOptionsAsync()

    {

        var inboxKeys = ChatInboxAssistantKeys.Parse(

            await SettingProvider.GetOrNullAsync(ChatSettingNames.Ai.InboxAssistantKeys));

        var inboxKeySet = ChatInboxAssistantAccessRules.Parse(

                await SettingProvider.GetOrNullAsync(ChatSettingNames.Ai.InboxAssistantAccessRules),

                inboxKeys)

            .Select(rule => rule.Key)

            .ToHashSet(StringComparer.Ordinal);



        if (HooshvareCatalogAppService is null)

        {

            return new List<ChatAssistantPickerOptionDto>();

        }



        var hooshvares = await HooshvareCatalogAppService.GetListAsync(new GetHooshvareCatalogInput

        {

            Kind = HooshvareKind.Assistant,

            IncludePublicOnly = true

        });



        var options = new List<ChatAssistantPickerOptionDto>();

        foreach (var hooshvare in hooshvares)

        {

            if (string.IsNullOrWhiteSpace(hooshvare.Key) || !inboxKeySet.Contains(hooshvare.Key))

            {

                continue;

            }



            if (!string.IsNullOrWhiteSpace(hooshvare.RequiredFeatureName)

                && !await FeatureChecker.IsEnabledAsync(hooshvare.RequiredFeatureName))

            {

                continue;

            }



            if (!await AssistantAccessChecker.CanAccessAsync(hooshvare.Id))

            {

                continue;

            }



            if (!await WorkspaceProvider.IsHealthyAsync(hooshvare.WorkspaceId))

            {

                continue;

            }



            options.Add(new ChatAssistantPickerOptionDto

            {

                Id = hooshvare.Id,

                DisplayName = hooshvare.DisplayName,

                WorkspaceId = hooshvare.WorkspaceId,

                WorkspaceName = hooshvare.WorkspaceName,

                IsDefault = string.Equals(hooshvare.Key, ChatHooshvareKeys.PublicAssistant.Key, StringComparison.Ordinal),

                Key = hooshvare.Key,

                ShortcutPromptsJson = hooshvare.ShortcutPromptsJson,

                AllowUserModelSelection = hooshvare.AllowUserModelSelection,

                AllowComposerEmoji = hooshvare.AllowComposerEmoji,

                AllowComposerAudio = hooshvare.AllowComposerAudio,

                AllowComposerAttachment = hooshvare.AllowComposerAttachment,

                AllowComposerContext = hooshvare.AllowComposerContext

            });

        }



        if (await FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents))

        {

            var agents = HooshvareCatalogAppService is null

                ? new List<HooshvareCatalogItemDto>()

                : await HooshvareCatalogAppService.GetListAsync(new GetHooshvareCatalogInput

            {

                Kind = HooshvareKind.Agent

            });

            foreach (var agent in agents)

            {

                if (!string.Equals(agent.Key, ChatHooshvareKeys.HomeAgent.Key, StringComparison.Ordinal))

                {

                    continue;

                }



                if (!await AssistantAccessChecker.CanAccessAsync(agent.Id))

                {

                    continue;

                }



                if (!await WorkspaceProvider.IsHealthyAsync(agent.WorkspaceId))

                {

                    continue;

                }



                options.Add(new ChatAssistantPickerOptionDto

                {

                    Id = agent.Id,

                    DisplayName = agent.DisplayName,

                    WorkspaceId = agent.WorkspaceId,

                    WorkspaceName = agent.WorkspaceName,

                    IsDefault = false,

                    Key = agent.Key,

                    ShortcutPromptsJson = agent.ShortcutPromptsJson,

                    AllowUserModelSelection = agent.AllowUserModelSelection,

                    AllowComposerEmoji = agent.AllowComposerEmoji,

                    AllowComposerAudio = agent.AllowComposerAudio,

                    AllowComposerAttachment = agent.AllowComposerAttachment,

                    AllowComposerContext = agent.AllowComposerContext

                });

            }

        }



        return options

            .OrderByDescending(item => item.IsDefault)

            .ThenBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase)

            .ToList();

    }



    protected virtual ChatAssistantAvailabilityDto Unavailable(

        string reasonCode,

        string messageKey,

        List<string> requiredFeatures,

        string? defaultWorkspaceName = null,

        int responseWaitSeconds = ChatAiResponseWait.DefaultSeconds)

    {

        return new ChatAssistantAvailabilityDto

        {

            IsAvailable = false,

            ReasonCode = reasonCode,

            MessageKey = messageKey,

            RequiredFeatures = requiredFeatures,

            DefaultWorkspaceName = defaultWorkspaceName,

            ResponseWaitSeconds = responseWaitSeconds

        };

    }

}

