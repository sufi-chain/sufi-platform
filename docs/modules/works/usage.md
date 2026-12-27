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
- `/panel/admin/works/inboxes`
- `/panel/admin/works/inboxes/{*Unused}`
- `/panel/admin/works/kb/import-review`
- `/panel/admin/works/kb/indexing-status`
- `/panel/admin/works/kb/projects/{ProjectId:guid}/categories`
- `/panel/admin/works/projects`
- `/panel/admin/works/projects/{ProjectId:guid}`
- `/panel/admin/works/projects/{ProjectId:guid}/kb-settings`
- `/panel/admin/works/projects/{ProjectId:guid}/livechat/inboxes/{InboxId:guid}`
- `/panel/admin/works/projects/{ProjectId:guid}/livechat/inboxes/new`
- `/panel/admin/works/projects/{ProjectId:guid}/settings`
- `/panel/works/budgets`
- `/panel/works/budgets/{ProjectId:guid}`
- `/panel/works/kb/articles`
- `/panel/works/kb/articles/{ArticleId:guid}/edit`
- `/panel/works/kb/articles/create`
- `/panel/works/livechat/console`
- `/panel/works/tickets/{TicketId:guid}`
- `/panel/works/work`
- `/panel/portal/works/my-tickets`
- `/panel/portal/works/my-tickets/{TicketId:guid}`
- `/panel/portal/works/my-tickets/new`
- `/support/chat`

Permission names for those screens are in [Permissions](permissions.md).