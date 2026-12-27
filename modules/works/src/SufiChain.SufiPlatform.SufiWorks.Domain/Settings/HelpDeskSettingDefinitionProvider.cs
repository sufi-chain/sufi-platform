using SufiChain.SufiPlatform.SufiWorks.Localization;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.Settings;

/// <summary>
/// Defines HelpDesk tenant settings.
/// </summary>
public class HelpDeskSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(
                HelpDeskSettings.DefaultAiHooshvareId,
                null,
                displayName: L("Setting:SufiWorks.DefaultAiHooshvareId"),
                description: L("Setting:SufiWorks.DefaultAiHooshvareId.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.TicketNumberPrefix,
                "HD-",
                displayName: L("Setting:SufiWorks.TicketNumberPrefix"),
                description: L("Setting:SufiWorks.TicketNumberPrefix.Description"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.TicketNumberSequenceStart,
                "1",
                displayName: L("Setting:SufiWorks.TicketNumberSequenceStart"),
                description: L("Setting:SufiWorks.TicketNumberSequenceStart.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatDefaultInboxId,
                null,
                displayName: L("Setting:SufiWorks.LiveChat.DefaultInboxId"),
                description: L("Setting:SufiWorks.LiveChat.DefaultInboxId.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatAutoHandoffToAiAfterMinutes,
                "0",
                displayName: L("Setting:SufiWorks.LiveChat.AutoHandoffToAiAfterMinutes"),
                description: L("Setting:SufiWorks.LiveChat.AutoHandoffToAiAfterMinutes.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatAllowOperatorSendDuringAiMode,
                "false",
                displayName: L("Setting:SufiWorks.LiveChat.AllowOperatorSendDuringAiMode"),
                description: L("Setting:SufiWorks.LiveChat.AllowOperatorSendDuringAiMode.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatQueueWaitWarnMinutes,
                "5",
                displayName: L("Setting:SufiWorks.LiveChat.QueueWaitWarnMinutes"),
                description: L("Setting:SufiWorks.LiveChat.QueueWaitWarnMinutes.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatWaitingIdleCloseMinutes,
                "30",
                displayName: L("Setting:SufiWorks.LiveChat.WaitingIdleCloseMinutes"),
                description: L("Setting:SufiWorks.LiveChat.WaitingIdleCloseMinutes.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatPresenceHeartbeatSeconds,
                "30",
                displayName: L("Setting:SufiWorks.LiveChat.Presence.HeartbeatSeconds"),
                description: L("Setting:SufiWorks.LiveChat.Presence.HeartbeatSeconds.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.TicketingRetentionClosedTicketDays,
                "0",
                displayName: L("Setting:SufiWorks.Ticketing.Retention.ClosedTicketDays"),
                description: L("Setting:SufiWorks.Ticketing.Retention.ClosedTicketDays.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.KnowledgeBasePublishingRequireApproval,
                "false",
                displayName: L("Setting:SufiWorks.KnowledgeBase.Publishing.RequireApproval"),
                description: L("Setting:SufiWorks.KnowledgeBase.Publishing.RequireApproval.Description"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.TicketingPostReplyToLinkedChat,
                "false",
                displayName: L("Setting:SufiWorks.Ticketing.PostReplyToLinkedChat"),
                description: L("Setting:SufiWorks.Ticketing.PostReplyToLinkedChat.Description"),
                isVisibleToClients: false,
                isInherited: true)
        );

        for (var index = 0; index < HelpDeskSettings.TicketingCannedResponsesChunkCount; index++)
        {
            context.Add(
                new SettingDefinition(
                    HelpDeskSettings.TicketingCannedResponsesChunk(index),
                    string.Empty,
                    displayName: L("Setting:SufiWorks.Ticketing.CannedResponsesChunk"),
                    description: L("Setting:SufiWorks.Ticketing.CannedResponsesChunk.Description"),
                    isVisibleToClients: false,
                    isInherited: false));
        }
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<HelpDeskResource>(name);
    }
}
