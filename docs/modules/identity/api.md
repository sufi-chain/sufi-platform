# Identity API

Generated from the composition host Swagger document at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## IdentityRole

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/identity/roles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/identity/roles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/identity/roles/all` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/identity/roles/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/identity/roles/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/identity/roles/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## IdentityRoleLookup

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/identity/roles/lookup` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/identity/roles/lookup/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## IdentitySettingsIntegration

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/integration-api/identity/settings/password-requirements` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## IdentityUser

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/identity/users` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/identity/users` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/identity/users/assignable-roles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/identity/users/by-email/{email}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/identity/users/by-username/{userName}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/identity/users/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/identity/users/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/identity/users/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/identity/users/{id}/roles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/identity/users/{id}/roles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## OrganizationUnit

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/identity/organization-units` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/identity/organization-units/available-members` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/identity/organization-units/available-roles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/identity/organization-units/members` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/identity/organization-units/members` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `PUT` | `/api/identity/organization-units/move` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/identity/organization-units/roles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/identity/organization-units/roles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/identity/organization-units/tree` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/identity/organization-units/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/identity/organization-units/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/identity/organization-units/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/identity/organization-units/{organizationUnitId}/members/{userId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/identity/organization-units/{organizationUnitId}/roles/{roleId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## OrganizationUnitIntegration

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/integration-api/identity/organization-units/display-names` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/integration-api/identity/organization-units/{organizationUnitId}/members/user-ids` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## OrganizationUnitLookup

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/identity/organization-units/lookup` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/identity/organization-units/lookup/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## SecurityLog

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/identity/security-logs` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/identity/security-logs/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## UserIntegration

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/integration-api/identity/users/by-username/{userName}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/integration-api/identity/users/count` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/integration-api/identity/users/count/roles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/integration-api/identity/users/search` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/integration-api/identity/users/search/by-ids` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/integration-api/identity/users/search/roles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/integration-api/identity/users/search/roles/by-names` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/integration-api/identity/users/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/integration-api/identity/users/{id}/role-names` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
