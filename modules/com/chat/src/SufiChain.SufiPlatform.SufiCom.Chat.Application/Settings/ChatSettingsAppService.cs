using Microsoft.AspNetCore.Authorization;

using Microsoft.Extensions.DependencyInjection;

using SufiChain.SufiPlatform.Identity;

using SufiChain.SufiPlatform.Features;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

using SufiChain.SufiPlatform.SufiCom.Chat.Features;

using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;

using SufiChain.SufiPlatform.Settings;

using Volo.Abp;

using Volo.Abp.Settings;



namespace SufiChain.SufiPlatform.SufiCom.Chat.Settings;



[Authorize(ChatPermissions.Settings.Manage)]

public class ChatSettingsAppService : ChatAppService, IChatSettingsAppService

{

    protected ISettingManager SettingManager { get; }

    new IFeatureChecker FeatureChecker { get; }

    protected IHooshvareCatalogAppService? HooshvareCatalogAppService { get; }

    protected IIdentityRoleRepository RoleRepository { get; }

    protected IChatAssistantAvailabilityCache AvailabilityCache { get; }



    public ChatSettingsAppService(

        ISettingManager settingManager,

        IFeatureChecker featureChecker,

        IHooshvareCatalogAppService hooshvareCatalogAppService,

        IIdentityRoleRepository roleRepository,

        IChatAssistantAvailabilityCache availabilityCache)

    {

        SettingManager = settingManager;

        FeatureChecker = featureChecker;

        HooshvareCatalogAppService = hooshvareCatalogAppService;

        RoleRepository = roleRepository;

        AvailabilityCache = availabilityCache;

    }



    public ChatSettingsAppService(

        ISettingManager settingManager,

        IFeatureChecker featureChecker,

        IIdentityRoleRepository roleRepository,

        IChatAssistantAvailabilityCache availabilityCache,

        IServiceProvider serviceProvider)

    {

        SettingManager = settingManager;

        FeatureChecker = featureChecker;

        RoleRepository = roleRepository;

        AvailabilityCache = availabilityCache;

        HooshvareCatalogAppService = serviceProvider.GetService<IHooshvareCatalogAppService>();

    }



    public virtual async Task<ChatSettingsDto> GetAsync()

    {

        var availableInboxAssistants = await GetAvailableInboxAssistantsAsync();

        var inboxAssistantKeys = ChatInboxAssistantKeys.Parse(

            await SettingProvider.GetOrNullAsync(ChatSettingNames.Ai.InboxAssistantKeys));

        var inboxAssistantAccessRules = ChatInboxAssistantAccessRules.Parse(

            await SettingProvider.GetOrNullAsync(ChatSettingNames.Ai.InboxAssistantAccessRules),

            inboxAssistantKeys);

        var availableRoles = await GetAvailableRolesAsync(inboxAssistantAccessRules);



        return new ChatSettingsDto

        {

            MaxConcurrentOpenSessions = await GetFeatureIntAsync(ChatFeatures.Usage.MaxConcurrentOpenSessions),

            MaxMessagesPerTenantPerDay = await GetFeatureIntAsync(ChatFeatures.Usage.MaxMessagesPerTenantPerDay),

            PublicAnonymous = await GetAnonymousTierAsync(),

            PublicAuthenticated = await GetTierAsync(

                ChatSettingNames.Usage.PublicAuthenticated.MaxSessionsPerUserPerDay,

                ChatSettingNames.Usage.PublicAuthenticated.MaxMessagesPerSession,

                ChatSettingNames.Usage.PublicAuthenticated.MaxAttachmentsPerSession,

                ChatSettingNames.Usage.PublicAuthenticated.MaxAttachmentBytesPerSession,

                ChatSettingNames.Usage.PublicAuthenticated.LimitExceededAction),

            Internal = await GetTierAsync(

                ChatSettingNames.Usage.Internal.MaxSessionsPerUserPerDay,

                ChatSettingNames.Usage.Internal.MaxMessagesPerSession,

                ChatSettingNames.Usage.Internal.MaxAttachmentsPerSession,

                ChatSettingNames.Usage.Internal.MaxAttachmentBytesPerSession,

                ChatSettingNames.Usage.Internal.LimitExceededAction),

            AiEnabled = await SettingProvider.IsTrueAsync(ChatSettingNames.Ai.Enabled),

            AiUsageGuardEnabled = await SettingProvider.IsTrueAsync(ChatSettingNames.Ai.UsageGuard),

            MaxRepliesPerSession = await GetIntAsync(ChatSettingNames.Ai.MaxRepliesPerSession),

            MaxTokensPerSession = await GetIntAsync(ChatSettingNames.Ai.MaxTokensPerSession),

            MaxTokensPerTenantPerDay = await GetIntAsync(ChatSettingNames.Ai.MaxTokensPerTenantPerDay),

            MaxAnonymousAiSessionsPerHour = await GetIntAsync(ChatSettingNames.Ai.MaxAnonymousAiSessionsPerHour),

            InboxAssistantAccessRules = inboxAssistantAccessRules.Select(ToDto).ToList(),

            AvailableInboxAssistants = availableInboxAssistants,

            AvailableRoles = availableRoles,

            MessageRetentionDays = await GetFeatureIntAsync(ChatFeatures.Retention.MessageRetentionDays),

            ClosedSessionRetentionDays = await GetFeatureIntAsync(ChatFeatures.Retention.ClosedSessionRetentionDays),

            UsageRecordRetentionDays = await GetFeatureIntAsync(ChatFeatures.Retention.UsageRecordRetentionDays),

            RealtimeEnabled = await FeatureChecker.IsEnabledAsync(ChatFeatures.Realtime),

            Attachments = await GetAttachmentSettingsAsync()

        };

    }



    public virtual async Task UpdateAsync(UpdateChatSettingsInput input)

    {

        var accessRules = await ValidateInboxAssistantAccessRulesAsync(input.InboxAssistantAccessRules);



        await SetAnonymousTierAsync(input.PublicAnonymous);

        await SetTierAsync(

            ChatSettingNames.Usage.PublicAuthenticated.MaxSessionsPerUserPerDay,

            ChatSettingNames.Usage.PublicAuthenticated.MaxMessagesPerSession,

            ChatSettingNames.Usage.PublicAuthenticated.MaxAttachmentsPerSession,

            ChatSettingNames.Usage.PublicAuthenticated.MaxAttachmentBytesPerSession,

            ChatSettingNames.Usage.PublicAuthenticated.LimitExceededAction,

            input.PublicAuthenticated);



        await SetTierAsync(

            ChatSettingNames.Usage.Internal.MaxSessionsPerUserPerDay,

            ChatSettingNames.Usage.Internal.MaxMessagesPerSession,

            ChatSettingNames.Usage.Internal.MaxAttachmentsPerSession,

            ChatSettingNames.Usage.Internal.MaxAttachmentBytesPerSession,

            ChatSettingNames.Usage.Internal.LimitExceededAction,

            input.Internal);



        await SetBoolAsync(ChatSettingNames.Ai.Enabled, input.AiEnabled);

        await SetBoolAsync(ChatSettingNames.Ai.UsageGuard, input.AiUsageGuardEnabled);

        await SetIntAsync(ChatSettingNames.Ai.MaxRepliesPerSession, input.MaxRepliesPerSession);

        await SetIntAsync(ChatSettingNames.Ai.MaxTokensPerSession, input.MaxTokensPerSession);

        await SetIntAsync(ChatSettingNames.Ai.MaxTokensPerTenantPerDay, input.MaxTokensPerTenantPerDay);

        await SetIntAsync(ChatSettingNames.Ai.MaxAnonymousAiSessionsPerHour, input.MaxAnonymousAiSessionsPerHour);

        await SetAsync(

            ChatSettingNames.Ai.InboxAssistantAccessRules,

            ChatInboxAssistantAccessRules.Serialize(accessRules));

        await SetAsync(

            ChatSettingNames.Ai.InboxAssistantKeys,

            ChatInboxAssistantKeys.SerializeConfigured(accessRules.Select(rule => rule.Key)));



        await SetAttachmentSettingsAsync(input.Attachments);

        await AvailabilityCache.InvalidateAsync(CurrentTenant.Id, hostWide: !CurrentTenant.Id.HasValue);

    }



    protected virtual async Task<List<ChatInboxAssistantCandidateDto>> GetAvailableInboxAssistantsAsync()

    {

        if (HooshvareCatalogAppService is null)

        {

            return new List<ChatInboxAssistantCandidateDto>();

        }



        var hooshvares = await HooshvareCatalogAppService.GetListAsync(new GetHooshvareCatalogInput

        {

            Kind = HooshvareKind.Assistant,

            IncludePublicOnly = true

        });



        return hooshvares

            .Where(item => !string.IsNullOrWhiteSpace(item.Key))

            .OrderBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase)

            .Select(item => new ChatInboxAssistantCandidateDto

            {

                Key = item.Key!,

                DisplayName = item.DisplayName

            })

            .ToList();

    }



    protected virtual async Task<List<ChatRoleOptionDto>> GetAvailableRolesAsync(

        IReadOnlyCollection<ChatInboxAssistantAccessRule> rules)

    {

        var roles = await RoleRepository.GetListAsync();

        var options = roles

            .OrderBy(role => role.Name, StringComparer.OrdinalIgnoreCase)

            .Select(role => new ChatRoleOptionDto

            {

                Id = role.Id,

                Name = role.Name

            })

            .ToList();

        var existingIds = options.Select(role => role.Id).ToHashSet();



        foreach (var missingRoleId in rules

                     .SelectMany(rule => rule.RoleIds)

                     .Where(roleId => !existingIds.Contains(roleId))

                     .Distinct())

        {

            options.Add(new ChatRoleOptionDto

            {

                Id = missingRoleId,

                Name = missingRoleId.ToString("D"),

                IsAvailable = false

            });

        }



        return options;

    }



    protected virtual async Task<List<ChatInboxAssistantAccessRule>> ValidateInboxAssistantAccessRulesAsync(

        IEnumerable<ChatInboxAssistantAccessRuleDto>? inputRules)

    {

        var normalized = (inputRules ?? Array.Empty<ChatInboxAssistantAccessRuleDto>())

            .Where(rule => !string.IsNullOrWhiteSpace(rule.Key))

            .GroupBy(rule => rule.Key.Trim(), StringComparer.Ordinal)

            .Select(group => new ChatInboxAssistantAccessRule

            {

                Key = group.Key,

                RoleIds = group

                    .SelectMany(rule => rule.RoleIds ?? new List<Guid>())

                    .Where(roleId => roleId != Guid.Empty)

                    .Distinct()

                    .ToList()

            })

            .ToList();



        var candidates = await GetAvailableInboxAssistantsAsync();

        var candidateKeys = candidates.Select(item => item.Key).ToHashSet(StringComparer.Ordinal);

        if (normalized.Any(rule => !candidateKeys.Contains(rule.Key)))

        {

            throw new BusinessException(ChatErrorCodes.InvalidInboxAssistantAccessRule);

        }



        var existingRules = ChatInboxAssistantAccessRules.Parse(

            await SettingProvider.GetOrNullAsync(ChatSettingNames.Ai.InboxAssistantAccessRules),

            ChatInboxAssistantKeys.Parse(

                await SettingProvider.GetOrNullAsync(ChatSettingNames.Ai.InboxAssistantKeys)));

        var existingRoleIds = existingRules.SelectMany(rule => rule.RoleIds).ToHashSet();

        var currentRoleIds = (await RoleRepository.GetListAsync()).Select(role => role.Id).ToHashSet();



        if (normalized

            .SelectMany(rule => rule.RoleIds)

            .Any(roleId => !currentRoleIds.Contains(roleId) && !existingRoleIds.Contains(roleId)))

        {

            throw new BusinessException(ChatErrorCodes.InvalidInboxAssistantAccessRule);

        }



        return normalized;

    }



    protected virtual ChatInboxAssistantAccessRuleDto ToDto(ChatInboxAssistantAccessRule rule)

    {

        return new ChatInboxAssistantAccessRuleDto

        {

            Key = rule.Key,

            RoleIds = rule.RoleIds.ToList()

        };

    }



    protected virtual async Task<ChatAttachmentSettingsDto> GetAttachmentSettingsAsync()

    {

        return new ChatAttachmentSettingsDto

        {

            EnableFileAttachments = await SettingProvider.IsTrueAsync(ChatSettingNames.General.EnableFileAttachments),

            EnableLocationSharing = await SettingProvider.IsTrueAsync(ChatSettingNames.Attachments.EnableLocationSharing),

            EnableVoiceMessages = await SettingProvider.IsTrueAsync(ChatSettingNames.Attachments.EnableVoiceMessages),

            EnableOperatorGallery = await SettingProvider.IsTrueAsync(ChatSettingNames.Attachments.EnableOperatorGallery),

            MaxFilesPerMessage = await GetIntAsync(ChatSettingNames.Attachments.MaxFilesPerMessage),

            MaxVoiceRecordingSeconds = await GetIntAsync(ChatSettingNames.Attachments.MaxVoiceRecordingSeconds),

            AllowedFileTypes = ParseAllowedFileTypes(await SettingProvider.GetOrNullAsync(ChatSettingNames.Attachments.AllowedFileTypes))

        };

    }



    protected virtual async Task SetAttachmentSettingsAsync(ChatAttachmentSettingsDto dto)

    {

        await SetBoolAsync(ChatSettingNames.General.EnableFileAttachments, dto.EnableFileAttachments);

        await SetBoolAsync(ChatSettingNames.Attachments.EnableLocationSharing, dto.EnableLocationSharing);

        await SetBoolAsync(ChatSettingNames.Attachments.EnableVoiceMessages, dto.EnableVoiceMessages);

        await SetBoolAsync(ChatSettingNames.Attachments.EnableOperatorGallery, dto.EnableOperatorGallery);

        await SetIntAsync(ChatSettingNames.Attachments.MaxFilesPerMessage, dto.MaxFilesPerMessage);

        await SetIntAsync(ChatSettingNames.Attachments.MaxVoiceRecordingSeconds, dto.MaxVoiceRecordingSeconds);

        await SetIntAsync(ChatSettingNames.Attachments.AllowedFileTypes, (int)dto.AllowedFileTypes);

    }



    protected virtual ChatAttachmentAllowedFileTypes ParseAllowedFileTypes(string? value)

    {

        return int.TryParse(value, out var flags)

            ? (ChatAttachmentAllowedFileTypes)flags

            : ChatAttachmentAllowedFileTypes.All;

    }



    protected virtual async Task<ChatUsageTierSettingsDto> GetAnonymousTierAsync()

    {

        var dto = await GetTierAsync(

            ChatSettingNames.Usage.PublicAnonymous.MaxSessionsPerUserPerDay,

            ChatSettingNames.Usage.PublicAnonymous.MaxMessagesPerSession,

            ChatSettingNames.Usage.PublicAnonymous.MaxAttachmentsPerSession,

            ChatSettingNames.Usage.PublicAnonymous.MaxAttachmentBytesPerSession,

            ChatSettingNames.Usage.PublicAnonymous.LimitExceededAction);



        dto.EnableIpGuard = await SettingProvider.IsTrueAsync(ChatSettingNames.Usage.PublicAnonymous.EnableIpGuard);

        dto.MaxSessionsPerIpPerDay = await GetIntAsync(ChatSettingNames.Usage.PublicAnonymous.MaxSessionsPerIpPerDay);

        dto.MaxMessagesPerIpPerDay = await GetIntAsync(ChatSettingNames.Usage.PublicAnonymous.MaxMessagesPerIpPerDay);

        dto.MaxAiSessionsPerIpPerHour = await GetIntAsync(ChatSettingNames.Usage.PublicAnonymous.MaxAiSessionsPerIpPerHour);

        dto.MaxMessagesBeforeSignupRequired = await GetIntAsync(ChatSettingNames.Usage.PublicAnonymous.MaxMessagesBeforeSignupRequired);

        dto.MaxAiQuestionsBeforeSignupRequired = await GetIntAsync(ChatSettingNames.Usage.PublicAnonymous.MaxAiQuestionsBeforeSignupRequired);



        return dto;

    }



    protected virtual async Task SetAnonymousTierAsync(ChatUsageTierSettingsDto dto)

    {

        await SetTierAsync(

            ChatSettingNames.Usage.PublicAnonymous.MaxSessionsPerUserPerDay,

            ChatSettingNames.Usage.PublicAnonymous.MaxMessagesPerSession,

            ChatSettingNames.Usage.PublicAnonymous.MaxAttachmentsPerSession,

            ChatSettingNames.Usage.PublicAnonymous.MaxAttachmentBytesPerSession,

            ChatSettingNames.Usage.PublicAnonymous.LimitExceededAction,

            dto);



        await SetBoolAsync(ChatSettingNames.Usage.PublicAnonymous.EnableIpGuard, dto.EnableIpGuard);

        await SetIntAsync(ChatSettingNames.Usage.PublicAnonymous.MaxSessionsPerIpPerDay, dto.MaxSessionsPerIpPerDay);

        await SetIntAsync(ChatSettingNames.Usage.PublicAnonymous.MaxMessagesPerIpPerDay, dto.MaxMessagesPerIpPerDay);

        await SetIntAsync(ChatSettingNames.Usage.PublicAnonymous.MaxAiSessionsPerIpPerHour, dto.MaxAiSessionsPerIpPerHour);

        await SetIntAsync(ChatSettingNames.Usage.PublicAnonymous.MaxMessagesBeforeSignupRequired, dto.MaxMessagesBeforeSignupRequired);

        await SetIntAsync(ChatSettingNames.Usage.PublicAnonymous.MaxAiQuestionsBeforeSignupRequired, dto.MaxAiQuestionsBeforeSignupRequired);

    }



    protected virtual async Task<ChatUsageTierSettingsDto> GetTierAsync(

        string maxSessionsKey,

        string maxMessagesKey,

        string maxAttachmentsKey,

        string maxAttachmentBytesKey,

        string limitExceededActionKey)

    {

        return new ChatUsageTierSettingsDto

        {

            MaxSessionsPerUserPerDay = await GetIntAsync(maxSessionsKey),

            MaxMessagesPerSession = await GetIntAsync(maxMessagesKey),

            MaxAttachmentsPerSession = await GetIntAsync(maxAttachmentsKey),

            MaxAttachmentBytesPerSession = await GetLongAsync(maxAttachmentBytesKey),

            LimitExceededAction = Enum.TryParse<LimitExceededAction>(

                await SettingProvider.GetOrNullAsync(limitExceededActionKey),

                out var action)

                ? action

                : LimitExceededAction.BlockSend

        };

    }



    protected virtual async Task SetTierAsync(

        string maxSessionsKey,

        string maxMessagesKey,

        string maxAttachmentsKey,

        string maxAttachmentBytesKey,

        string limitExceededActionKey,

        ChatUsageTierSettingsDto dto)

    {

        await SetIntAsync(maxSessionsKey, dto.MaxSessionsPerUserPerDay);

        await SetIntAsync(maxMessagesKey, dto.MaxMessagesPerSession);

        await SetIntAsync(maxAttachmentsKey, dto.MaxAttachmentsPerSession);

        await SetLongAsync(maxAttachmentBytesKey, dto.MaxAttachmentBytesPerSession);

        await SetAsync(limitExceededActionKey, dto.LimitExceededAction.ToString());

    }



    protected virtual async Task<int> GetIntAsync(string name)

    {

        return int.TryParse(await SettingProvider.GetOrNullAsync(name), out var value) ? value : 0;

    }



    protected virtual async Task<int> GetFeatureIntAsync(string name)

    {

        return int.TryParse(await FeatureChecker.GetOrNullAsync(name), out var value) ? value : 0;

    }



    protected virtual async Task<long> GetLongAsync(string name)

    {

        return long.TryParse(await SettingProvider.GetOrNullAsync(name), out var value) ? value : 0L;

    }



    protected virtual Task SetIntAsync(string name, int value)

    {

        return SetAsync(name, value.ToString());

    }



    protected virtual Task SetLongAsync(string name, long value)

    {

        return SetAsync(name, value.ToString());

    }



    protected virtual Task SetBoolAsync(string name, bool value)

    {

        return SetAsync(name, value.ToString().ToLowerInvariant());

    }



    protected virtual Task SetAsync(string name, string? value)

    {

        return SettingManager.SetForTenantOrGlobalAsync(CurrentTenant.Id, name, value);

    }

}

