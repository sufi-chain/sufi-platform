using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

/// <summary>
/// Drops the portal assistant snapshot when the settings or features that gate it change.
/// A host or edition change bumps the host stamp, which is part of every tenant key.
/// A tenant change bumps only that tenant's stamp.
/// </summary>
public class ChatAssistantAvailabilityInvalidator :
    ILocalEventHandler<EntityChangedEventData<Setting>>,
    ILocalEventHandler<EntityChangedEventData<FeatureValue>>,
    ITransientDependency
{
    protected IChatAssistantAvailabilityCache AvailabilityCache { get; }

    public ChatAssistantAvailabilityInvalidator(IChatAssistantAvailabilityCache availabilityCache)
    {
        AvailabilityCache = availabilityCache;
    }

    public virtual async Task HandleEventAsync(EntityChangedEventData<Setting> eventData)
    {
        if (!AffectsAssistantAvailability(eventData.Entity.Name))
        {
            return;
        }

        await InvalidateScopeAsync(
            eventData.Entity.ProviderName,
            eventData.Entity.ProviderKey,
            TenantSettingValueProvider.ProviderName);
    }

    public virtual Task HandleEventAsync(EntityChangedEventData<FeatureValue> eventData)
    {
        return InvalidateScopeAsync(
            eventData.Entity.ProviderName,
            eventData.Entity.ProviderKey,
            TenantFeatureValueProvider.ProviderName);
    }

    public static bool AffectsAssistantAvailability(string? settingName)
    {
        return settingName == ChatSettingNames.Ai.Enabled
            || settingName == ChatSettingNames.Ai.ResponseWaitSeconds
            || settingName == ChatSettingNames.Ai.InboxAssistantKeys
            || settingName == ChatSettingNames.Ai.InboxAssistantAccessRules;
    }

    protected virtual Task InvalidateScopeAsync(string? providerName, string? providerKey, string tenantProviderName)
    {
        var tenantId = TryGetTenantId(providerName, providerKey, tenantProviderName);
        return AvailabilityCache.InvalidateAsync(tenantId, hostWide: tenantId == null);
    }

    protected static Guid? TryGetTenantId(string? providerName, string? providerKey, string tenantProviderName)
    {
        if (!string.Equals(providerName, tenantProviderName, StringComparison.Ordinal))
        {
            return null;
        }

        return Guid.TryParse(providerKey, out var tenantId) ? tenantId : null;
    }
}
