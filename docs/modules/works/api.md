# HelpDesk API

Generated from the composition host Swagger document at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## HelpDeskRagProjectCatalogIntegration

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/works/kb/rag-projects` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/rag-projects/catalog` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/works/kb/rag-projects/validate` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## KBArticle

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/works/kb/articles` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/works/kb/articles` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/works/kb/articles/public` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/articles/public-visibility/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/articles/public/related` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/articles/public/{projectId}/{languageCode}/{slug}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/articles/public/{projectId}/{languageCode}/{slug}/v/{versionNumber}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `DELETE` | `/api/works/kb/articles/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/articles/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/works/kb/articles/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/works/kb/articles/{id}/archive` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/works/kb/articles/{id}/publish` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/works/kb/articles/{id}/unpublish` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/works/kb/articles/{id}/view-count` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## KBArticleFeedback

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/works/kb/public/feedback` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## KBArticleIndexingStatus

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/works/kb/articles/indexing-status/list` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/works/kb/articles/indexing-status/{articleId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/works/kb/articles/indexing-status/{articleId}/retry` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## KBArticleTag

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/works/kb/articles/{articleId}/tags` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/works/kb/articles/{articleId}/tags/sync` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/works/kb/articles/{articleId}/tags/{tagId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/works/kb/articles/{articleId}/tags/{tagId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## KBArticleTagsLookup

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/works/kb/tags` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/works/kb/tags/search` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## KBArticleVersion

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/works/kb/articles/{articleId}/versions` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/works/kb/articles/{articleId}/versions/compare` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/works/kb/articles/{articleId}/versions/{versionNumber}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/works/kb/articles/{articleId}/versions/{versionNumber}/restore` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## KBFile

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/works/kb/files/attach-existing` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/works/kb/files/upload` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/works/kb/files/{articleId}/{fileId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/files/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## KBFileImport

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/works/kb/files/import` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/works/kb/files/import/{fileId}/markdown` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## KBProject

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/works/kb/projects` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/projects/public/by-slug/{slug}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/projects/public/default` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/projects/public/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/projects/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## KBPublicCategory

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/works/kb/public/projects/{projectId}/categories/editor-tree` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/public/projects/{projectId}/languages/{languageCode}/categories/tree` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## KBRagSmokeTest

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/works/kb/ai/rag-smoke-test/projects/{projectId}/articles/{articleId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## KBSearch

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/works/kb/search` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/works/kb/search/facets` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/works/kb/search/reindex` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## KBStorageAdmin

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/works/kb/storage/branches` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/works/kb/storage/status` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/works/kb/storage/tags` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## LiveChatInbox

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/admin/livechat/inboxes` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/admin/livechat/inboxes` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/admin/livechat/inboxes/by-project/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/admin/livechat/inboxes/default-choices` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/admin/livechat/inboxes/published-intake-forms` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `DELETE` | `/api/admin/livechat/inboxes/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/admin/livechat/inboxes/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/admin/livechat/inboxes/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/admin/livechat/inboxes/{id}/rotate-token` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## LiveChatPresence

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/admin/livechat/presence/heartbeat` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/admin/livechat/presence/me` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/admin/livechat/presence/status` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## LiveChatSession

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/admin/livechat/sessions` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/admin/livechat/sessions/bulk-close` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/admin/livechat/sessions/queue/ai-active` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/admin/livechat/sessions/queue/my-active` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/admin/livechat/sessions/queue/waiting` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/admin/livechat/sessions/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/admin/livechat/sessions/{id}/claim` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/admin/livechat/sessions/{id}/close` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/admin/livechat/sessions/{id}/reply` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/admin/livechat/sessions/{id}/return-to-waiting` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/admin/livechat/sessions/{id}/take-over` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/admin/livechat/sessions/{id}/transcript` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/admin/livechat/sessions/{id}/transfer/ai` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/admin/livechat/sessions/{id}/transfer/operator` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## LiveChatTicket

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/admin/livechat/tickets/available` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/admin/livechat/tickets/from-chat` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## LiveChatVisitor

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/public/livechat/contact` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/public/livechat/human` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/public/livechat/inbox` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/public/livechat/intake` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/public/livechat/message` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/public/livechat/rating` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/public/livechat/session` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/public/livechat/transcript/{chatSessionId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## LiveChatVisitorOnboarding

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/admin/livechat/visitor-onboarding/create-user` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/admin/livechat/visitor-onboarding/session/{sessionProfileId}/contact` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/admin/livechat/visitor-onboarding/session/{sessionProfileId}/invite` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

SufiOSS also publishes HelpDesk Ticketing conventional routes that the composition host Swagger does not list. These rows come from OSS Swagger at `/swagger/v1/swagger.json`.

## AgentCapacity

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/agent-capacity` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/agent-capacity/mine` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/agent-capacity/set` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## AgentPresence

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/agent-presence/heartbeat` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/agent-presence/my-status` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/agent-presence/set-status` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## CannedResponse

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/canned-response` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/canned-response` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/canned-response/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/canned-response/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## HelpDeskBudget

| Method | Path | Auth | Body |
|---|---|---|---|
| `DELETE` | `/api/app/help-desk-budget/{id}/budget` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/help-desk-budget/{id}/budget` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/help-desk-budget/{id}/manual-cost` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `DELETE` | `/api/app/help-desk-budget/{id}/person-rate` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `DELETE` | `/api/app/help-desk-budget/{id}/role-rate` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/help-desk-budget/budget` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/help-desk-budget/export` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/help-desk-budget/manual-cost` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/help-desk-budget/person-rate` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/help-desk-budget/project-choices` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/help-desk-budget/projects` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/help-desk-budget/report` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/help-desk-budget/role-rate` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/help-desk-budget/save-block-setting` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## NotificationPreference

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/notification-preference/matrix` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/notification-preference/reset-matrix/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/notification-preference/save-matrix` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## PriorityRule

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/priority-rule` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/priority-rule` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/priority-rule/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/priority-rule/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/priority-rule/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/priority-rule/{id}/set-active` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## RoutingRule

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/routing-rule` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/routing-rule` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/routing-rule/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/routing-rule/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/routing-rule/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/routing-rule/{id}/set-active` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## SlaPolicy

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/sla-policy` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/sla-policy` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/sla-policy/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/sla-policy/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/sla-policy/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/sla-policy/{id}/set-active` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/sla-policy/{id}/set-target` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/sla-policy/{id}/target` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## Ticket

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket/{id}/assign/{agentId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket/{id}/assignment-candidates` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket/{id}/available-transitions` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/cancel` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/claim` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/close` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/mark-waiting/{waitingStatusId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/reassign/{agentId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/refer-to-organization-unit` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket/{id}/reopen` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/resolve` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket/{id}/resume` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/set-priority` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/set-requester/{requesterUserId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/start` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/submit-transition` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket/{id}/transition-screen/{toStatusId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/{id}/transition/{toStatusId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket/create-assignee-options` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket/project-filter-options` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket/team-queue` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket/ticket-from-chat` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketAgentMcp

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-agent-mcp` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-agent-mcp/assign` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-agent-mcp/search` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketAi

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-ai/availability/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-ai/draft-reply/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-ai/is-available` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-ai/split-into-subtasks/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-ai/suggest-assignee-and-labels/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-ai/suggest-reply/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-ai/summarize/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-ai/triage/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketAutomationRule

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-automation-rule` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-automation-rule` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket-automation-rule/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-automation-rule/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-automation-rule/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-automation-rule/{id}/runs` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketBoard

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-board` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-board` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket-board/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-board/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-board/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-board/{id}/copy-to-project` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-board/{id}/save-query` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketBoardAi

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-board-ai/find-stuck-or-overdue` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-board-ai/suggest-rebalance` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-board-ai/summarize` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketBoardAiMcp

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-board-ai-mcp/find-stuck-or-overdue` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-board-ai-mcp/suggest-rebalance` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-board-ai-mcp/summarize` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketBoardCardLayout

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-board-card-layout` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-board-card-layout` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket-board-card-layout/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-board-card-layout/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-board-card-layout/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-board-card-layout/by-board/{boardId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-board-card-layout/cards` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-board-card-layout/custom-field-definitions/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-board-card-layout/or-create` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketBoardLane

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-board-lane/ancestors/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-board-lane/check-saved-query` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-board-lane/column` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-board-lane/quick-filter-options/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketBoardMove

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-board-move/move` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketBulkEdit

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-bulk-edit/apply` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketComment

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-comment` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `DELETE` | `/api/app/ticket-comment/attachment` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-comment/internal-note/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-comment/reply/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketFile

| Method | Path | Auth | Body |
|---|---|---|---|
| `DELETE` | `/api/app/ticket-file` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-file` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-file/attach-existing` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body. Accepts a pending ticket upload, or a `HelpDeskProject` file already stored on `HelpDeskTicketAttachments` for that ticket's project. |
| `POST` | `/api/app/ticket-file/upload` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-file/upload-pending` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketIntake

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-intake/answer` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-intake/projects` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-intake/save-settings/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-intake/settings/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-intake/start` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketIssueLink

| Method | Path | Auth | Body |
|---|---|---|---|
| `DELETE` | `/api/app/ticket-issue-link` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-issue-link` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-issue-link` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket-issue-link/{id}/type` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-issue-link/search` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-issue-link/type` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-issue-link/types` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketIssueType

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-issue-type` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket-issue-type/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-issue-type/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-issue-type/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-issue-type/{id}/custom-field-schema` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-issue-type/by-project/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-issue-type/published-forms` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketJqlSearch

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-jql-search/search` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-jql-search/suggest` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-jql-search/validate` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketKbDraft

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-kb-draft/kb-draft-from-ticket` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketLabel

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-label` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-label/set-names/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketPortal

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-portal` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-portal/{id}/my` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-portal/{id}/reply` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-portal/my-list` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketRelease

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-release/{id}/archive-version` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `DELETE` | `/api/app/ticket-release/{id}/component` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-release/{id}/component` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-release/{id}/release-version` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `DELETE` | `/api/app/ticket-release/{id}/version` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-release/{id}/version` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-release/component` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-release/components/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-release/roadmap/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-release/set-ticket-links/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-release/ticket-links/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-release/version` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-release/versions/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketReport

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-report/cumulative-flow` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-report/cycle-time` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-report/summary` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketSavedFilter

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-saved-filter` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-saved-filter` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket-saved-filter/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-saved-filter/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketSprint

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-sprint` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket-sprint/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-sprint/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-sprint/{id}/complete` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-sprint/{id}/start` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-sprint/board` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-sprint/epic-progress/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-sprint/open-list/{projectId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-sprint/set-estimate/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket-sprint/tickets/{sprintId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-sprint/tickets/{sprintId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketSprintBoard

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-sprint-board/header` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketStatusHistory

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-status-history` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketTimeline

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-timeline` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketWatcher

| Method | Path | Auth | Body |
|---|---|---|---|
| `DELETE` | `/api/app/ticket-watcher` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-watcher` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-watcher` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-watcher/unwatch/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-watcher/watch/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## TicketWorkflow

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/ticket-workflow` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-workflow` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket-workflow/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-workflow/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-workflow/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-workflow/copy-to-project/{workflowId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-workflow/published-forms` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `DELETE` | `/api/app/ticket-workflow/status` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-workflow/status` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-workflow/status-options` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/ticket-workflow/status/{workflowId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket-workflow/transition` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-workflow/transition-screen` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-workflow/transition/{workflowId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## TicketWorkLog

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/app/ticket-work-log` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/ticket-work-log/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/ticket-work-log/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/ticket-work-log/set-remaining-estimate/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/ticket-work-log/ticket-time/{ticketId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/ticket-work-log/timesheet` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## WorkQueue

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/work-queue` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/work-queue` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/work-queue/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/work-queue/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/work-queue/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/work-queue/{id}/set-active` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

