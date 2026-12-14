using SufiChain.SufiPlatform.HelpDesk.Localization;
using SufiChain.SufiPlatform.HelpDesk.Settings;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.HelpDesk.Settings;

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
                displayName: L("Setting:SufiHelpDesk.DefaultAiHooshvareId"),
                description: L("Setting:SufiHelpDesk.DefaultAiHooshvareId.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.TicketNumberPrefix,
                "HD-",
                displayName: L("Setting:SufiHelpDesk.TicketNumberPrefix"),
                description: L("Setting:SufiHelpDesk.TicketNumberPrefix.Description"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.TicketNumberSequenceStart,
                "1",
                displayName: L("Setting:SufiHelpDesk.TicketNumberSequenceStart"),
                description: L("Setting:SufiHelpDesk.TicketNumberSequenceStart.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatDefaultInboxId,
                null,
                displayName: L("Setting:SufiHelpDesk.LiveChat.DefaultInboxId"),
                description: L("Setting:SufiHelpDesk.LiveChat.DefaultInboxId.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatAutoHandoffToAiAfterMinutes,
                "0",
                displayName: L("Setting:SufiHelpDesk.LiveChat.AutoHandoffToAiAfterMinutes"),
                description: L("Setting:SufiHelpDesk.LiveChat.AutoHandoffToAiAfterMinutes.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatAllowOperatorSendDuringAiMode,
                "false",
                displayName: L("Setting:SufiHelpDesk.LiveChat.AllowOperatorSendDuringAiMode"),
                description: L("Setting:SufiHelpDesk.LiveChat.AllowOperatorSendDuringAiMode.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatQueueWaitWarnMinutes,
                "5",
                displayName: L("Setting:SufiHelpDesk.LiveChat.QueueWaitWarnMinutes"),
                description: L("Setting:SufiHelpDesk.LiveChat.QueueWaitWarnMinutes.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatWaitingIdleCloseMinutes,
                "30",
                displayName: L("Setting:SufiHelpDesk.LiveChat.WaitingIdleCloseMinutes"),
                description: L("Setting:SufiHelpDesk.LiveChat.WaitingIdleCloseMinutes.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.LiveChatPresenceHeartbeatSeconds,
                "30",
                displayName: L("Setting:SufiHelpDesk.LiveChat.Presence.HeartbeatSeconds"),
                description: L("Setting:SufiHelpDesk.LiveChat.Presence.HeartbeatSeconds.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.TicketingRetentionClosedTicketDays,
                "0",
                displayName: L("Setting:SufiHelpDesk.Ticketing.Retention.ClosedTicketDays"),
                description: L("Setting:SufiHelpDesk.Ticketing.Retention.ClosedTicketDays.Description"),
                isVisibleToClients: false,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.KnowledgeBasePublishingRequireApproval,
                "false",
                displayName: L("Setting:SufiHelpDesk.KnowledgeBase.Publishing.RequireApproval"),
                description: L("Setting:SufiHelpDesk.KnowledgeBase.Publishing.RequireApproval.Description"),
                isVisibleToClients: true,
                isInherited: true),

            new SettingDefinition(
                HelpDeskSettings.TicketingPostReplyToLinkedChat,
                "false",
                displayName: L("Setting:SufiHelpDesk.Ticketing.PostReplyToLinkedChat"),
                description: L("Setting:SufiHelpDesk.Ticketing.PostReplyToLinkedChat.Description"),
                isVisibleToClients: false,
                isInherited: true)
        );

        for (var index = 0; index < HelpDeskSettings.TicketingCannedResponsesChunkCount; index++)
        {
            context.Add(
                new SettingDefinition(
                    HelpDeskSettings.TicketingCannedResponsesChunk(index),
                    string.Empty,
                    displayName: L("Setting:SufiHelpDesk.Ticketing.CannedResponsesChunk"),
                    description: L("Setting:SufiHelpDesk.Ticketing.CannedResponsesChunk.Description"),
                    isVisibleToClients: false,
                    isInherited: false));
        }
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<HelpDeskResource>(name);
    }
}
