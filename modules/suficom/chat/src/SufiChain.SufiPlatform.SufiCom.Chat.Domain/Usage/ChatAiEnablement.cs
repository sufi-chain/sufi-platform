using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Usage;

/// <summary>
/// Server gate for Chat AI work. The edition feature and the tenant setting must both be on.
/// <see cref="ChatSettingNames.Ai.Enabled"/> defaults to false. Callers read this when the work
/// runs, including a turn that was queued while the setting was still on.
/// </summary>
public interface IChatAiEnablement
{
    Task<bool> IsInvocationAllowedAsync(CancellationToken cancellationToken = default);
}

public class ChatAiEnablement : IChatAiEnablement, ITransientDependency
{
    protected ISettingProvider SettingProvider { get; }
    protected IAbpLazyServiceProvider LazyServiceProvider { get; }

    public ChatAiEnablement(ISettingProvider settingProvider, IAbpLazyServiceProvider lazyServiceProvider)
    {
        SettingProvider = settingProvider;
        LazyServiceProvider = lazyServiceProvider;
    }

    public virtual async Task<bool> IsInvocationAllowedAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // SufiFeatureChecker constructs ABP's FeatureChecker, which constructs the Redis lock.
        // Read the feature when an AI call runs, not when the visitor host resolves this service.
        var features = LazyServiceProvider.LazyGetRequiredService<IFeatureChecker>();
        if (!await features.IsEnabledAsync(ChatFeatures.Ai.Enable))
        {
            return false;
        }

        return await SettingProvider.IsTrueAsync(ChatSettingNames.Ai.Enabled);
    }
}
