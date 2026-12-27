using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

/// <summary>
/// The public launcher is on only when the widget feature is on and a default inbox is configured.
/// </summary>
public class VisitorChatLauncherSource : IVisitorChatLauncherSource, ITransientDependency
{
    private readonly IFeatureChecker _features;
    private readonly ISettingProvider _settings;

    public VisitorChatLauncherSource(IFeatureChecker features, ISettingProvider settings)
    {
        _features = features;
        _settings = settings;
    }

    public virtual async Task<bool> IsEnabledAsync()
    {
        if (!await _features.IsEnabledAsync(HelpDeskFeatures.Names.LiveChat)
            || !await _features.IsEnabledAsync(HelpDeskFeatures.Names.LiveChatWidget))
        {
            return false;
        }

        var raw = await _settings.GetOrNullAsync(HelpDeskSettings.LiveChatDefaultInboxId);
        return Guid.TryParse(raw, out var inboxId) && inboxId != Guid.Empty;
    }
}
