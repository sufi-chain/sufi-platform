# Short Link Generator API

Generated from the composition host Swagger document at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## ShortLinksSettings

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/short-link/settings` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/short-link/settings` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## ShortUrl

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/short-link/short-urls` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/short-link/short-urls` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/short-link/short-urls/by-code/{shortCode}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/short-link/short-urls/generate` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/short-link/short-urls/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/short-link/short-urls/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/short-link/short-urls/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/short-link/short-urls/{id}/analytics` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## ShortUrlRedirect

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/short-link/redirect/{baseKey}/{shortCode}` | anonymous or cookie | none |
