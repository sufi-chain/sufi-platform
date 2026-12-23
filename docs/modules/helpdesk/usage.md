# HelpDesk Usage

HelpDesk covers the help desk core, knowledge base, ticketing, and live chat.

## Application services

- `IAgentCapacityAppService`
- `IAgentPresenceAppService`
- `ICannedResponseAppService`
- `IHelpDeskBudgetAppService`
- `IHelpDeskKbEvidenceMcpAppService`
- `IHelpDeskKbGuidanceMcpAppService`
- `IHelpDeskProjectAccessAppService`
- `IHelpDeskProjectAiWorkspaceAssignmentAppService`
- `IHelpDeskProjectAppService`
- `IHelpDeskSettingsAppService`
- `IKBArticleAppService`
- `IKBArticleFeedbackAppService`
- `IKBArticleIndexingStatusAppService`
- `IKBArticleTagAppService`
- `IKBArticleVersionAppService`
- `IKBEditorAiModeratorAppService`
- `IKBFileAppService`
- `IKBProjectAppService`
- `IKBPublicCategoryAppService`
- `IKBRagSmokeTestAppService`
- `IKBSearchAppService`
- `IKBStorageAdminAppService`
- `ILiveChatCrmInvitationBridgeAppService`
- `ILiveChatInboxAppService`
- `ILiveChatPresenceAppService`
- `ILiveChatSessionAppService`
- `ILiveChatTicketAppService`
- `ILiveChatVisitorAppService`
- `ILiveChatVisitorOnboardingAppService`
- `INotificationPreferenceAppService`
- `IPriorityRuleAppService`
- `IRoutingRuleAppService`
- `ISlaPolicyAppService`
- `ITicketAiAppService`
- `ITicketAppService`
- `ITicketAutomationRuleAppService`
- `ITicketBoardAiAppService`
- `ITicketBoardAppService`
- `ITicketBoardCardLayoutAppService`
- `ITicketBoardLaneAppService`
- `ITicketBoardMoveAppService`
- `ITicketBulkEditAppService`
- `ITicketCommentAppService`
- `ITicketFileAppService`
- `ITicketIntakeAppService`
- `ITicketIssueLinkAppService`
- `ITicketIssueTypeAppService`
- `ITicketJqlSearchAppService`
- `ITicketKbDraftAppService`
- `ITicketLabelAppService`
- `ITicketPortalAppService`
- `ITicketReleaseAppService`
- `ITicketReportAppService`
- `ITicketSavedFilterAppService`
- `ITicketSprintAppService`
- `ITicketSprintBoardAppService`
- `ITicketStatusHistoryAppService`
- `ITicketTimelineAppService`
- `ITicketWatcherAppService`
- `ITicketWorkflowAppService`
- `ITicketWorkLogAppService`
- `IWorkQueueAppService`

## Blazor routes

- `/kb`
- `/kb/{ProjectKey}`
- `/kb/{ProjectKey}/{LanguageCode}`
- `/kb/{ProjectKey}/{LanguageCode}/articles/{Slug}`
- `/kb/{ProjectKey}/{LanguageCode}/articles/{Slug}/v/{VersionNumber:int}`
- `/kb/{ProjectKey}/{LanguageCode}/categories/{CategorySlug}`
- `/kb/{ProjectKey}/{LanguageCode}/search`
- `/{Culture}/kb`
- `/{Culture}/kb/{ProjectKey}`
- `/{Culture}/kb/{ProjectKey}/{LanguageCode}`
- `/panel/admin/helpdesk/inboxes`
- `/panel/admin/helpdesk/inboxes/{*Unused}`
- `/panel/admin/helpdesk/kb/import-review`
- `/panel/admin/helpdesk/kb/indexing-status`
- `/panel/admin/helpdesk/kb/projects/{ProjectId:guid}/categories`
- `/panel/admin/helpdesk/projects`
- `/panel/admin/helpdesk/projects/{ProjectId:guid}`
- `/panel/admin/helpdesk/projects/{ProjectId:guid}/kb-settings`
- `/panel/admin/helpdesk/projects/{ProjectId:guid}/livechat/inboxes/{InboxId:guid}`
- `/panel/admin/helpdesk/projects/{ProjectId:guid}/livechat/inboxes/new`
- `/panel/admin/helpdesk/projects/{ProjectId:guid}/settings`
- `/panel/helpdesk/budgets`
- `/panel/helpdesk/budgets/{ProjectId:guid}`
- `/panel/helpdesk/kb/articles`
- `/panel/helpdesk/kb/articles/{ArticleId:guid}/edit`
- `/panel/helpdesk/kb/articles/create`
- `/panel/helpdesk/livechat/console`
- `/panel/helpdesk/tickets/{TicketId:guid}`
- `/panel/helpdesk/work`
- `/panel/portal/helpdesk/my-tickets`
- `/panel/portal/helpdesk/my-tickets/{TicketId:guid}`
- `/panel/portal/helpdesk/my-tickets/new`
- `/support/chat`

Permission names for those screens are in [Permissions](permissions.md).