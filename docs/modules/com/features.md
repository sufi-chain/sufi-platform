# SufiCom Features

SufiCom sends and receives email, SMS, and voice, and it includes chat, the chat bot, business channels, and provider projects.

## Implemented surface

- `IBotChannelBindingAppService`
- `IBotDefinitionAppService`
- `IBotDefinitionLookupAppService`
- `IBotIntakeFlowAppService`
- `IBotSessionAppService`
- `IChannelAppService`
- `IChannelInboundMessageAppService`
- `IChatAiUsageAppService`
- `IChatAssistantAvailabilityAppService`
- `IChatComposerCapabilitiesAppService`
- `IChatComposerUploadAppService`
- `IChatContactAppService`
- `IChatMessageAppService`
- `IChatOperatorHooshvareAppService`
- `IChatQuestionCardAppService`
- `IChatSessionAppService`
- `IChatSettingsAppService`
- `IChatTimeoutSettingsAppService`
- `IConversationLinkAppService`
- `IEmailChannelConfigurationAppService`
- `IForeignHostTelegramAppService`
- `IInboxNotificationAppService`
- `IMessageLogAppService`
- `IMessageTemplateAppService`
- `IMessageTemplateEditorAiAppService`
- `INotificationComposerAppService`
- `ISmsProviderConfigurationAppService`
- `ISufiComSettingsAppService`
- `ITelegramBotConnectionAppService`
- `ITelegramConnectionAppService`
- `ITicketEmailConfigurationAppService`
- `IVoiceProviderConfigurationAppService`

## Routes

- `/bot/{BindingKey}`
- `/help`
- `/help/{BindingKey}`
- `/panel/admin/communications/channels`
- `/panel/admin/communications/chat/sessions`
- `/panel/admin/communications/chat/sessions/{Id:guid}`
- `/panel/admin/communications/chat/settings`
- `/panel/admin/communications/chat/usage`
- `/panel/admin/communications/chat-bot/bots`
- `/panel/admin/communications/chat-bot/bots/{BotId:guid}`
- `/panel/admin/communications/chat-bot/bots/{BotId:guid}/channels`
- `/panel/admin/communications/chat-bot/bots/{BotId:guid}/flow`
- `/panel/admin/communications/chat-bot/bots/{BotId:guid}/sessions`
- `/panel/admin/communications/providers/email-config`
- `/panel/admin/communications/providers/logs`
- `/panel/admin/communications/providers/sms-config`
- `/panel/admin/communications/providers/templates`
- `/panel/admin/communications/providers/templates/{TemplateId:guid}/edit`
- `/panel/admin/communications/providers/templates/create`
- `/panel/admin/communications/providers/voice-config`
- `/panel/admin/communications/telegram/connections`
- `/panel/communications/chat/operator`
- `/panel/communications/providers/notifications/compose`
- `/panel/communications/providers/notifications/dashboard`
- `/panel/crm/notifications/compose`
- `/panel/portal/communications/chat/inbox`
- `/panel/portal/communications/chat/inbox/{RouteAssistantId:guid?}`
- `/panel/portal/communications/chat/inbox/mobile`
- `/panel/portal/communications/inbox`
- `/panel/portal/communications/inbox/mobile`

## Feature names

- `Chat.Ai.AnonymousHandoff`
- `Chat.Ai.Enable`
- `Chat.Ai.MaxRepliesPerSession`
- `Chat.Ai.MaxTokensPerTenantPerDay`
- `Chat.Ai.UsageGuard`
- `Chat.Attachments`
- `Chat.Enable`
- `Chat.PublicWidget`
- `Chat.Realtime`
- `Chat.Retention.ClosedSessionRetentionDays`
- `Chat.Retention.MessageRetentionDays`
- `Chat.Retention.UsageRecordRetentionDays`
- `Chat.Usage.MaxConcurrentOpenSessions`
- `Chat.Usage.MaxMessagesPerTenantPerDay`
- `ChatBot.AiReplies`
- `ChatBot.Enable`
- `SufiCom.Channels`
- `SufiCom.Email.Channel`
- `SufiCom.Email.Enable`
- `SufiCom.Enable`
- `SufiCom.Inbox`
- `SufiCom.Logs`
- `SufiCom.Sms`
- `SufiCom.Telegram.Channel`
- `SufiCom.Telegram.StrictFirstContact`
- `SufiCom.Templates`
- `SufiCom.Usage.MaxEmailPerMonth`
- `SufiCom.Usage.MaxSmsPerMonth`
- `SufiCom.Usage.MaxVoicePerMonth`
- `SufiCom.Voice`
- `SufiCom.Voice.Channel`