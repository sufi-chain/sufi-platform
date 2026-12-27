using SufiChain.SufiPlatform.SufiWorks.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.Options;

/// <inheritdoc />
public class HelpDeskOptionsProvider : IHelpDeskOptionsProvider, ITransientDependency
{
    protected ISettingProvider SettingProvider { get; }

    public HelpDeskOptionsProvider(ISettingProvider settingProvider)
    {
        SettingProvider = settingProvider;
    }

    public virtual async Task<HelpDeskOptions> GetAsync(CancellationToken cancellationToken = default)
    {
        var defaultAiHooshvareIdStr = await SettingProvider.GetOrNullAsync(HelpDeskSettings.DefaultAiHooshvareId);
        var defaultInboxIdStr = await SettingProvider.GetOrNullAsync(HelpDeskSettings.LiveChatDefaultInboxId);

        return new HelpDeskOptions
        {
            DefaultAiHooshvareId = Guid.TryParse(defaultAiHooshvareIdStr, out var defaultAiHooshvareId) ? defaultAiHooshvareId : null,
            TicketNumberPrefix = await SettingProvider.GetOrNullAsync(HelpDeskSettings.TicketNumberPrefix) ?? "HD-",
            TicketNumberSequenceStart = await SettingProvider.GetAsync<int>(HelpDeskSettings.TicketNumberSequenceStart),
            LiveChatDefaultInboxId = Guid.TryParse(defaultInboxIdStr, out var inboxId) ? inboxId : null,
            LiveChatAutoHandoffToAiAfterMinutes = await SettingProvider.GetAsync<int>(HelpDeskSettings.LiveChatAutoHandoffToAiAfterMinutes),
            LiveChatAllowOperatorSendDuringAiMode = await SettingProvider.GetAsync<bool>(HelpDeskSettings.LiveChatAllowOperatorSendDuringAiMode),
            TicketingRetentionClosedTicketDays = await SettingProvider.GetAsync<int>(HelpDeskSettings.TicketingRetentionClosedTicketDays),
            TicketingPostReplyToLinkedChat = await SettingProvider.GetAsync<bool>(HelpDeskSettings.TicketingPostReplyToLinkedChat)
        };
    }
}
