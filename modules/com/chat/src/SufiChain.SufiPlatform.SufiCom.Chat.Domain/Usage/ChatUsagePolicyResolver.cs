using System;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Usage;

public class ChatUsagePolicyResolver : IChatUsagePolicyResolver, ITransientDependency
{
    protected ISettingProvider SettingProvider { get; }
    protected IAbpLazyServiceProvider LazyServiceProvider { get; }

    public ChatUsagePolicyResolver(ISettingProvider settingProvider, IAbpLazyServiceProvider lazyServiceProvider)
    {
        SettingProvider = settingProvider;
        LazyServiceProvider = lazyServiceProvider;
    }

    public virtual async Task<ChatUsagePolicy> ResolveAsync(
        AccessMode accessMode,
        CancellationToken cancellationToken = default)
    {
        return accessMode switch
        {
            AccessMode.PublicAnonymous => await ResolveAnonymousAsync(),
            AccessMode.Internal => await ResolveInternalAsync(),
            _ => await ResolveAuthenticatedAsync()
        };
    }

    public virtual async Task<ChatAiUsagePolicy> ResolveAiAsync(CancellationToken cancellationToken = default)
    {
        return new ChatAiUsagePolicy
        {
            Enabled = await SettingProvider.IsTrueAsync(ChatSettingNames.Ai.Enabled),
            UsageGuardEnabled = await SettingProvider.IsTrueAsync(ChatSettingNames.Ai.UsageGuard),
            RequireOperatorForAnonymousHandoff = await SettingProvider.IsTrueAsync(ChatSettingNames.Ai.RequireOperatorForAnonymousHandoff),
            MaxRepliesPerSession = await GetPlanOrSettingIntAsync(
                ChatFeatures.AiLimits.MaxRepliesPerSession,
                ChatSettingNames.Ai.MaxRepliesPerSession),
            MaxTokensPerSession = await SettingProvider.GetAsync<int>(ChatSettingNames.Ai.MaxTokensPerSession),
            MaxTokensPerTenantPerDay = await GetPlanOrSettingIntAsync(
                ChatFeatures.AiLimits.MaxTokensPerTenantPerDay,
                ChatSettingNames.Ai.MaxTokensPerTenantPerDay),
            MaxAnonymousAiSessionsPerHour = await SettingProvider.GetAsync<int>(ChatSettingNames.Ai.MaxAnonymousAiSessionsPerHour),
            MaxSuggestionsPerOperatorPerDay = await SettingProvider.GetAsync<int>(ChatSettingNames.Ai.MaxSuggestionsPerOperatorPerDay),
            MaxSummariesPerOperatorPerDay = await SettingProvider.GetAsync<int>(ChatSettingNames.Ai.MaxSummariesPerOperatorPerDay),
            MaxHooshvareMessagesPerArticlePerDay = await SettingProvider.GetAsync<int>(ChatSettingNames.Ai.MaxHooshvareMessagesPerArticlePerDay),
            MaxRagChunksPerRequest = await SettingProvider.GetAsync<int>(ChatSettingNames.Ai.MaxRagChunksPerRequest)
        };
    }

    protected virtual async Task<ChatUsagePolicy> ResolveAnonymousAsync()
    {
        return new ChatUsagePolicy
        {
            AccessMode = AccessMode.PublicAnonymous,
            MaxSessionsPerUserPerDay = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.PublicAnonymous.MaxSessionsPerUserPerDay),
            MaxMessagesPerSession = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.PublicAnonymous.MaxMessagesPerSession),
            MaxAttachmentsPerSession = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.PublicAnonymous.MaxAttachmentsPerSession),
            MaxAttachmentBytesPerSession = await SettingProvider.GetAsync<long>(ChatSettingNames.Usage.PublicAnonymous.MaxAttachmentBytesPerSession),
            EnableAnonymousIpGuard = await SettingProvider.IsTrueAsync(ChatSettingNames.Usage.PublicAnonymous.EnableIpGuard),
            MaxSessionsPerIpPerDay = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.PublicAnonymous.MaxSessionsPerIpPerDay),
            MaxMessagesPerIpPerDay = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.PublicAnonymous.MaxMessagesPerIpPerDay),
            MaxAiSessionsPerIpPerHour = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.PublicAnonymous.MaxAiSessionsPerIpPerHour),
            MaxMessagesBeforeSignupRequired = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.PublicAnonymous.MaxMessagesBeforeSignupRequired),
            MaxAiQuestionsBeforeSignupRequired = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.PublicAnonymous.MaxAiQuestionsBeforeSignupRequired),
            LimitExceededAction = await GetLimitExceededActionAsync(ChatSettingNames.Usage.PublicAnonymous.LimitExceededAction)
        };
    }

    protected virtual async Task<ChatUsagePolicy> ResolveAuthenticatedAsync()
    {
        return new ChatUsagePolicy
        {
            AccessMode = AccessMode.PublicAuthenticated,
            MaxSessionsPerUserPerDay = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.PublicAuthenticated.MaxSessionsPerUserPerDay),
            MaxMessagesPerSession = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.PublicAuthenticated.MaxMessagesPerSession),
            MaxAttachmentsPerSession = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.PublicAuthenticated.MaxAttachmentsPerSession),
            MaxAttachmentBytesPerSession = await SettingProvider.GetAsync<long>(ChatSettingNames.Usage.PublicAuthenticated.MaxAttachmentBytesPerSession),
            LimitExceededAction = await GetLimitExceededActionAsync(ChatSettingNames.Usage.PublicAuthenticated.LimitExceededAction)
        };
    }

    protected virtual async Task<ChatUsagePolicy> ResolveInternalAsync()
    {
        return new ChatUsagePolicy
        {
            AccessMode = AccessMode.Internal,
            MaxSessionsPerUserPerDay = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.Internal.MaxSessionsPerUserPerDay),
            MaxMessagesPerSession = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.Internal.MaxMessagesPerSession),
            MaxAttachmentsPerSession = await SettingProvider.GetAsync<int>(ChatSettingNames.Usage.Internal.MaxAttachmentsPerSession),
            MaxAttachmentBytesPerSession = await SettingProvider.GetAsync<long>(ChatSettingNames.Usage.Internal.MaxAttachmentBytesPerSession),
            LimitExceededAction = await GetLimitExceededActionAsync(ChatSettingNames.Usage.Internal.LimitExceededAction)
        };
    }

    protected virtual async Task<LimitExceededAction> GetLimitExceededActionAsync(string settingName)
    {
        var value = await SettingProvider.GetOrNullAsync(settingName);
        return Enum.TryParse<LimitExceededAction>(value, ignoreCase: true, out var action)
            ? action
            : LimitExceededAction.BlockSend;
    }

    /// <summary>
    /// Prefer edition/tenant feature values for plan-owned meters; fall back to settings when unset.
    /// </summary>
    protected virtual async Task<int> GetPlanOrSettingIntAsync(string featureName, string settingName)
    {
        // Only AI plan meters read features. Resolving FeatureChecker here constructs
        // DynamicFeatureDefinitionStore and the Redis lock, which CI composition cannot open.
        var featureValue = await LazyServiceProvider.LazyGetRequiredService<IFeatureChecker>().GetOrNullAsync(featureName);
        if (!string.IsNullOrWhiteSpace(featureValue) && int.TryParse(featureValue, out var fromFeature))
        {
            return fromFeature;
        }

        return await SettingProvider.GetAsync<int>(settingName);
    }
}
