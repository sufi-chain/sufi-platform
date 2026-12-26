# Tags Management API

Generated from the composition host Swagger document at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## Tag

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/tags/tags` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/tags/tags` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/tags/tags/scope/{scope}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/tags/tags/search` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/tags/tags/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/tags/tags/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/tags/tags/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## TagLink

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/tags/tag-links/assign` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/tags/tag-links/by-entity` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/tags/tag-links/by-tag/{tagId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/tags/tag-links/unassign` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
