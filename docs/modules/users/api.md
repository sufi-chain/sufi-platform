# Users API

The composition host does not publish a controller for this module.
SufiOSS exposes the application services as conventional routes from OSS Swagger at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## UserLookup

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/user-lookup/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/user-lookup/count` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/user-lookup/search` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

