# Users API

The composition host does not publish a controller for this module.
SufiOSS exposes the application services as conventional routes from OSS Swagger at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## UserLookup

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/user-lookup/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/app/user-lookup/count` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/app/user-lookup/search` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

