# Short Link Generator API

Generated from the composition host Swagger document at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## ShortLinksSettings

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/short-link/settings` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/short-link/settings` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## ShortUrl

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/short-link/short-urls` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/short-link/short-urls` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/short-link/short-urls/by-code/{shortCode}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/short-link/short-urls/generate` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/short-link/short-urls/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/short-link/short-urls/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/short-link/short-urls/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/short-link/short-urls/{id}/analytics` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## ShortUrlRedirect

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/short-link/redirect/{baseKey}/{shortCode}` | anonymous or cookie | none |
