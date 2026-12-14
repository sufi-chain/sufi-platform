# SufiCom API

## Application service contracts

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

## HTTP controllers

- `ChatAiUsageController`
- `ChatAssistantController`
- `ChatAttachmentController`
- `ChatComposerCapabilitiesController`
- `ChatComposerUploadController`
- `ChatContactController`
- `ChatController`
- `ChatIntegrationController`
- `ChatMessageController`
- `ChatOperatorHooshvareController`
- `ChatSessionController`
- `ChatSettingsController`
- `ChatTranscriptController`
- `ConversationLinkController`
- `PublicBotController`
- `TelegramBotWebhookController`
- `TelegramBridgeController`

HttpApi projects, when listed in [Architecture](architecture.md), expose the application services through the standard ABP dynamic API and any controller in this list.