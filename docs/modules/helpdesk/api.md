# HelpDesk API

Generated from the composition host Swagger document at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## HelpDeskRagProjectCatalogIntegration

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/helpdesk/kb/rag-projects` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/rag-projects/catalog` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/helpdesk/kb/rag-projects/validate` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## KBArticle

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/helpdesk/kb/articles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/helpdesk/kb/articles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/helpdesk/kb/articles/public` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/articles/public-visibility/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/articles/public/related` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/articles/public/{projectId}/{languageCode}/{slug}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/articles/public/{projectId}/{languageCode}/{slug}/v/{versionNumber}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/helpdesk/kb/articles/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/articles/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/helpdesk/kb/articles/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/helpdesk/kb/articles/{id}/archive` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/helpdesk/kb/articles/{id}/publish` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/helpdesk/kb/articles/{id}/unpublish` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/helpdesk/kb/articles/{id}/view-count` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## KBArticleFeedback

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/helpdesk/kb/public/feedback` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## KBArticleIndexingStatus

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/helpdesk/kb/articles/indexing-status/list` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/helpdesk/kb/articles/indexing-status/{articleId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/helpdesk/kb/articles/indexing-status/{articleId}/retry` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## KBArticleTag

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/helpdesk/kb/articles/{articleId}/tags` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/helpdesk/kb/articles/{articleId}/tags/sync` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/helpdesk/kb/articles/{articleId}/tags/{tagId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/helpdesk/kb/articles/{articleId}/tags/{tagId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## KBArticleTagsLookup

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/helpdesk/kb/tags` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/helpdesk/kb/tags/search` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## KBArticleVersion

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/helpdesk/kb/articles/{articleId}/versions` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/helpdesk/kb/articles/{articleId}/versions/compare` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/helpdesk/kb/articles/{articleId}/versions/{versionNumber}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/helpdesk/kb/articles/{articleId}/versions/{versionNumber}/restore` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## KBFile

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/helpdesk/kb/files/attach-existing` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/helpdesk/kb/files/upload` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/helpdesk/kb/files/{articleId}/{fileId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/files/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## KBFileImport

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/helpdesk/kb/files/import` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/helpdesk/kb/files/import/{fileId}/markdown` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## KBProject

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/helpdesk/kb/projects` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/projects/public/by-slug/{slug}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/projects/public/default` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/projects/public/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/projects/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## KBPublicCategory

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/helpdesk/kb/public/projects/{projectId}/categories/editor-tree` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/public/projects/{projectId}/languages/{languageCode}/categories/tree` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## KBRagSmokeTest

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/helpdesk/kb/ai/rag-smoke-test/projects/{projectId}/articles/{articleId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## KBSearch

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/helpdesk/kb/search` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/helpdesk/kb/search/facets` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/helpdesk/kb/search/reindex` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## KBStorageAdmin

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/helpdesk/kb/storage/branches` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/helpdesk/kb/storage/status` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/helpdesk/kb/storage/tags` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## LiveChatInbox

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/admin/livechat/inboxes` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/admin/livechat/inboxes` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/admin/livechat/inboxes/by-project/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/admin/livechat/inboxes/default-choices` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/admin/livechat/inboxes/published-intake-forms` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/admin/livechat/inboxes/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/admin/livechat/inboxes/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/admin/livechat/inboxes/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/admin/livechat/inboxes/{id}/rotate-token` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## LiveChatPresence

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/admin/livechat/presence/heartbeat` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/admin/livechat/presence/me` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/admin/livechat/presence/status` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## LiveChatSession

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/admin/livechat/sessions` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/admin/livechat/sessions/bulk-close` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/admin/livechat/sessions/queue/ai-active` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/admin/livechat/sessions/queue/my-active` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/admin/livechat/sessions/queue/waiting` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/admin/livechat/sessions/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/admin/livechat/sessions/{id}/claim` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/admin/livechat/sessions/{id}/close` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/admin/livechat/sessions/{id}/reply` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/admin/livechat/sessions/{id}/return-to-waiting` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/admin/livechat/sessions/{id}/take-over` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/admin/livechat/sessions/{id}/transcript` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/admin/livechat/sessions/{id}/transfer/ai` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/admin/livechat/sessions/{id}/transfer/operator` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## LiveChatTicket

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/admin/livechat/tickets/available` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/admin/livechat/tickets/from-chat` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## LiveChatVisitor

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/public/livechat/contact` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/public/livechat/human` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/public/livechat/inbox` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/public/livechat/intake` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/public/livechat/message` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/public/livechat/rating` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/public/livechat/session` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/public/livechat/transcript/{chatSessionId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## LiveChatVisitorOnboarding

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/admin/livechat/visitor-onboarding/create-user` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/admin/livechat/visitor-onboarding/session/{sessionProfileId}/contact` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/admin/livechat/visitor-onboarding/session/{sessionProfileId}/invite` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

SufiOSS also publishes HelpDesk Ticketing conventional routes that the composition host Swagger does not list. These rows come from OSS Swagger at `/swagger/v1/swagger.json`.

## AgentCapacity

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/agent-capacity` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/agent-capacity/mine` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/agent-capacity/set` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## AgentPresence

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/agent-presence/heartbeat` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/agent-presence/my-status` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/agent-presence/set-status` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## CannedResponse

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/canned-response` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/canned-response` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/canned-response/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/canned-response/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## HelpDeskBudget

| Method | Path | Auth | Body |
|---|---|---|---|
| `DELETE` | `/api/app/help-desk-budget/{id}/budget` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/help-desk-budget/{id}/budget` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/help-desk-budget/{id}/manual-cost` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/app/help-desk-budget/{id}/person-rate` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/app/help-desk-budget/{id}/role-rate` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/help-desk-budget/budget` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/help-desk-budget/export` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/help-desk-budget/manual-cost` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/help-desk-budget/person-rate` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/help-desk-budget/project-choices` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/help-desk-budget/projects` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/help-desk-budget/report` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/help-desk-budget/role-rate` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/help-desk-budget/save-block-setting` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## NotificationPreference

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/notification-preference/matrix` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/notification-preference/reset-matrix/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/notification-preference/save-matrix` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## PriorityRule

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/priority-rule` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/priority-rule` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/priority-rule/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/priority-rule/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/priority-rule/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/priority-rule/{id}/set-active` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## RoutingRule

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/routing-rule` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/routing-rule` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/routing-rule/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/routing-rule/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/routing-rule/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/routing-rule/{id}/set-active` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## SlaPolicy

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/sla-policy` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/sla-policy` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/sla-policy/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/sla-policy/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/sla-policy/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/sla-policy/{id}/set-active` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/sla-policy/{id}/set-target` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/sla-policy/{id}/target` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## Ticket

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket/{id}/assign/{agentId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket/{id}/assignment-candidates` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket/{id}/available-transitions` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/cancel` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/claim` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/close` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/mark-waiting/{waitingStatusId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/reassign/{agentId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/refer-to-organization-unit` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket/{id}/reopen` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/resolve` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket/{id}/resume` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/set-priority` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/set-requester/{requesterUserId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/start` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/submit-transition` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket/{id}/transition-screen/{toStatusId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/{id}/transition/{toStatusId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket/create-assignee-options` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket/project-filter-options` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket/team-queue` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket/ticket-from-chat` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketAgentMcp

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-agent-mcp` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-agent-mcp/assign` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-agent-mcp/search` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketAi

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-ai/availability/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-ai/draft-reply/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-ai/is-available` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-ai/split-into-subtasks/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-ai/suggest-assignee-and-labels/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-ai/suggest-reply/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-ai/summarize/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-ai/triage/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketAutomationRule

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-automation-rule` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-automation-rule` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket-automation-rule/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-automation-rule/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-automation-rule/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-automation-rule/{id}/runs` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketBoard

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-board` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-board` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket-board/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-board/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-board/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-board/{id}/copy-to-project` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-board/{id}/save-query` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketBoardAi

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-board-ai/find-stuck-or-overdue` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-board-ai/suggest-rebalance` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-board-ai/summarize` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketBoardAiMcp

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-board-ai-mcp/find-stuck-or-overdue` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-board-ai-mcp/suggest-rebalance` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-board-ai-mcp/summarize` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketBoardCardLayout

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-board-card-layout` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-board-card-layout` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket-board-card-layout/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-board-card-layout/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-board-card-layout/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-board-card-layout/by-board/{boardId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-board-card-layout/cards` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-board-card-layout/custom-field-definitions/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-board-card-layout/or-create` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketBoardLane

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-board-lane/ancestors/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-board-lane/check-saved-query` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-board-lane/column` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-board-lane/quick-filter-options/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketBoardMove

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-board-move/move` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketBulkEdit

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-bulk-edit/apply` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketComment

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-comment` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/app/ticket-comment/attachment` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-comment/internal-note/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-comment/reply/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketFile

| Method | Path | Auth | Body |
|---|---|---|---|
| `DELETE` | `/api/app/ticket-file` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-file` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-file/attach-existing` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body. Accepts a pending ticket upload, or a `HelpDeskProject` file already stored on `HelpDeskTicketAttachments` for that ticket's project. |
| `POST` | `/api/app/ticket-file/upload` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-file/upload-pending` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketIntake

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-intake/answer` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-intake/projects` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-intake/save-settings/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-intake/settings/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-intake/start` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketIssueLink

| Method | Path | Auth | Body |
|---|---|---|---|
| `DELETE` | `/api/app/ticket-issue-link` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-issue-link` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-issue-link` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket-issue-link/{id}/type` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-issue-link/search` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-issue-link/type` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-issue-link/types` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketIssueType

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-issue-type` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket-issue-type/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-issue-type/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-issue-type/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-issue-type/{id}/custom-field-schema` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-issue-type/by-project/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-issue-type/published-forms` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketJqlSearch

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-jql-search/search` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-jql-search/suggest` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-jql-search/validate` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketKbDraft

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-kb-draft/kb-draft-from-ticket` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketLabel

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-label` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-label/set-names/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketPortal

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-portal` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-portal/{id}/my` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-portal/{id}/reply` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-portal/my-list` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketRelease

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-release/{id}/archive-version` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/app/ticket-release/{id}/component` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-release/{id}/component` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-release/{id}/release-version` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/app/ticket-release/{id}/version` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-release/{id}/version` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-release/component` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-release/components/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-release/roadmap/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-release/set-ticket-links/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-release/ticket-links/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-release/version` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-release/versions/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketReport

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-report/cumulative-flow` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-report/cycle-time` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-report/summary` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketSavedFilter

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-saved-filter` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-saved-filter` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket-saved-filter/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-saved-filter/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketSprint

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-sprint` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket-sprint/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-sprint/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-sprint/{id}/complete` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-sprint/{id}/start` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-sprint/board` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-sprint/epic-progress/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-sprint/open-list/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-sprint/set-estimate/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket-sprint/tickets/{sprintId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-sprint/tickets/{sprintId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketSprintBoard

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-sprint-board/header` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketStatusHistory

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-status-history` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketTimeline

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-timeline` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketWatcher

| Method | Path | Auth | Body |
|---|---|---|---|
| `DELETE` | `/api/app/ticket-watcher` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-watcher` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-watcher` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-watcher/unwatch/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-watcher/watch/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## TicketWorkflow

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-workflow` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-workflow` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket-workflow/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-workflow/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-workflow/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-workflow/copy-to-project/{workflowId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-workflow/published-forms` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/app/ticket-workflow/status` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-workflow/status` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-workflow/status-options` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/ticket-workflow/status/{workflowId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket-workflow/transition` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-workflow/transition-screen` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-workflow/transition/{workflowId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TicketWorkLog

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-work-log` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/ticket-work-log/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/ticket-work-log/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/ticket-work-log/set-remaining-estimate/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/app/ticket-work-log/ticket-time/{ticketId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/ticket-work-log/timesheet` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## WorkQueue

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/work-queue` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/work-queue` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/app/work-queue/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/work-queue/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/app/work-queue/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/app/work-queue/{id}/set-active` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

