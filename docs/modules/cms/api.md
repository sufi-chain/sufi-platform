# SufiCMS API

Generated from the composition host Swagger document at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## Analytics

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/analytics/dashboard` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## CmsDelivery

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/cms-delivery/bundle` | anonymous or cookie | none |
| `POST` | `/api/app/cms-delivery/resolve` | anonymous or cookie | JSON body |
| `GET` | `/api/app/cms-delivery/robots` | anonymous or cookie | none |
| `GET` | `/api/app/cms-delivery/sitemap` | anonymous or cookie | none |
| `GET` | `/api/app/cms-delivery/stamp` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/blog` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/bundle` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/categories/{name}` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/pages` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/pages/{slug}` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/posts` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/posts/{slug}` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/resolve` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/robots` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/search` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/site` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/sitemap` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/stamp` | anonymous or cookie | none |
| `GET` | `/api/cms/delivery/v1/tags` | anonymous or cookie | none |

## CmsInlineEdit

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/cms/inline-edit/element` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/cms/inline-edit/image` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/cms/inline-edit/section` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/cms/inline-edit/section-action` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## CmsMedia

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/media` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/media/usage-counts` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/cms/media/{fileId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/media/{fileId}/usage` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## CmsPageTag

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/cms/page-tags` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/cms/page-tags/search` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/page-tags/{pageId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/cms/page-tags/{pageId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## CmsPendingAction

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/pending-actions` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/pending-actions/publish-queue` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/pending-actions/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/pending-actions/{id}/confirm` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/cms/pending-actions/{id}/reject` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## CmsPreview

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/preview/pages/by-slug` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/preview/pages/{pageId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/preview/site` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/preview/site/css` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/preview/site/js` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## CmsPreviewShare

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/cms/preview-shares` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/cms/preview-shares/{pageId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## CmsReview

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/cms/review/approve` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/cms/review/queue` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/review/request` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/cms/review/request-changes` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## CmsSiteTransfer

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/transfer/export` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/transfer/import` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | multipart/form-data |
| `GET` | `/api/cms/transfer/starters` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/transfer/starters/{key}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## CmsWebhook

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/webhooks` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/webhooks` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/cms/webhooks/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/cms/webhooks/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/cms/webhooks/{id}/deliveries` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/webhooks/{id}/rotate-secret` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/webhooks/{id}/test` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## EngagementModeration

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/engagement/comments` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/engagement/comments/pending` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/cms/engagement/comments/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/cms/engagement/comments/{id}/moderate` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## Page

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/pages` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/pages` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/cms/pages/list-defaults` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/pages/section-templates` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/pages/section-templates/import` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/cms/pages/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/pages/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/cms/pages/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `PUT` | `/api/cms/pages/{id}/draft` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/cms/pages/{id}/duplicate` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/cms/pages/{id}/lock` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/pages/{id}/lock` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/pages/{id}/outline` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/pages/{id}/publish` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/cms/pages/{id}/schedule` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/pages/{id}/schedule` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/cms/pages/{id}/section-template` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `PUT` | `/api/cms/pages/{id}/seo` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/cms/pages/{id}/unpublish` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/pages/{id}/variants` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/cms/pages/{id}/variants/{culture}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## PageRevision

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/revisions` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/revisions/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/revisions/{id}/restore` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## PublicAnalytics

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/cms/public/analytics/capture` | anonymous or cookie | JSON body |

## PublicCmsTag

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/public/tags/scope/{scope}` | anonymous or cookie | none |

## PublicEngagement

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/cms/public/engagement/comments` | anonymous or cookie | JSON body |
| `POST` | `/api/cms/public/engagement/ratings` | anonymous or cookie | JSON body |
| `POST` | `/api/cms/public/engagement/reactions` | anonymous or cookie | JSON body |
| `GET` | `/api/cms/public/engagement/{pageId}` | anonymous or cookie | none |

## PublicSeo

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/public/seo/redirect` | anonymous or cookie | none |
| `GET` | `/api/cms/public/seo/robots` | anonymous or cookie | none |
| `GET` | `/api/cms/public/seo/sitemap` | anonymous or cookie | none |
| `GET` | `/api/cms/public/seo/sitemap-delivery` | anonymous or cookie | none |

## Seo

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/seo/pages` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/seo/redirects` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/seo/redirects` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/cms/seo/redirects/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/cms/seo/redirects/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/cms/seo/robots` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/cms/seo/robots` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## SiteSettings

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/site` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/site/ai-usage` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/cms/site/assets` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/cms/site/assets/discard` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/cms/site/assets/publish` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/cms/site/available-cultures` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/cms/site/cultures` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `PUT` | `/api/cms/site/design-system` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `PUT` | `/api/cms/site/general` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `PUT` | `/api/cms/site/layout` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/cms/site/onboarding/complete` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
