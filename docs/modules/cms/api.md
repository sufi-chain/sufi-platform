# SufiCMS API

Generated from the composition host Swagger document at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## Analytics

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/analytics/dashboard` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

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
| `POST` | `/api/cms/inline-edit/element` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/cms/inline-edit/image` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/cms/inline-edit/section` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/cms/inline-edit/section-action` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## CmsMedia

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/media` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/media/usage-counts` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/cms/media/{fileId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/media/{fileId}/usage` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## CmsPageTag

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/cms/page-tags` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/cms/page-tags/search` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/page-tags/{pageId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/cms/page-tags/{pageId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## CmsPendingAction

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/pending-actions` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/pending-actions/publish-queue` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/pending-actions/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/pending-actions/{id}/confirm` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/cms/pending-actions/{id}/reject` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## CmsPreview

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/preview/pages/by-slug` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/preview/pages/{pageId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/preview/site` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/preview/site/css` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/preview/site/js` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## CmsPreviewShare

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/cms/preview-shares` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/cms/preview-shares/{pageId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## CmsReview

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/cms/review/approve` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/cms/review/queue` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/review/request` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/cms/review/request-changes` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## CmsSiteTransfer

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/transfer/export` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/transfer/import` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | multipart/form-data |
| `GET` | `/api/cms/transfer/starters` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/transfer/starters/{key}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## CmsWebhook

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/webhooks` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/webhooks` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/cms/webhooks/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/cms/webhooks/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/cms/webhooks/{id}/deliveries` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/webhooks/{id}/rotate-secret` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/webhooks/{id}/test` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## EngagementModeration

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/engagement/comments` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/engagement/comments/pending` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `DELETE` | `/api/cms/engagement/comments/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/cms/engagement/comments/{id}/moderate` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## Page

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/pages` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/pages` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/cms/pages/list-defaults` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/pages/section-templates` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/pages/section-templates/import` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/cms/pages/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/pages/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/cms/pages/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `PUT` | `/api/cms/pages/{id}/draft` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/cms/pages/{id}/duplicate` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/cms/pages/{id}/lock` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/pages/{id}/lock` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/pages/{id}/outline` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/pages/{id}/publish` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/cms/pages/{id}/schedule` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/pages/{id}/schedule` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/cms/pages/{id}/section-template` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `PUT` | `/api/cms/pages/{id}/seo` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/cms/pages/{id}/unpublish` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/pages/{id}/variants` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/cms/pages/{id}/variants/{culture}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## PageRevision

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/revisions` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/revisions/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/revisions/{id}/restore` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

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
| `GET` | `/api/cms/seo/pages` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/seo/redirects` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/seo/redirects` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/cms/seo/redirects/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/cms/seo/redirects/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/cms/seo/robots` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/cms/seo/robots` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## SiteSettings

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/cms/site` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/site/ai-usage` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/cms/site/assets` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/cms/site/assets/discard` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/cms/site/assets/publish` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/cms/site/available-cultures` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/cms/site/cultures` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `PUT` | `/api/cms/site/design-system` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `PUT` | `/api/cms/site/general` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `PUT` | `/api/cms/site/layout` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/cms/site/onboarding/complete` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
