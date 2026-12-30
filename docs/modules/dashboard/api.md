# Dashboard API

The composition host does not publish a controller for this module.
SufiOSS exposes the application services as conventional routes from OSS Swagger at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## DashboardSettings

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/dashboard-settings` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/dashboard-settings` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## DashboardShortcut

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/dashboard-shortcut/available` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/dashboard-shortcut/my-shortcuts` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/dashboard-shortcut/reorder-shortcuts` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/dashboard-shortcut/shortcut` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/dashboard-shortcut/shortcut` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## SufiDashboard

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/sufi-dashboard` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/sufi-dashboard/stats-catalog` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

