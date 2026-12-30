# SufiCRM API

Generated from the composition host Swagger document at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## Activity

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/activity` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/activity` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/activity/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/activity/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/activity/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## Company

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/company` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/company` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/company/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/company/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/company/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## Contact

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/crm/contacts` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/crm/contacts` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/crm/contacts/import` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/crm/contacts/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/crm/contacts/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/crm/contacts/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/crm/contacts/{id}/resend-invitation` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/crm/contacts/{id}/revoke-invitation` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/crm/contacts/{id}/send-invitation` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## ContactCompanyLink

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/contact-company-link/by-company/{companyId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/contact-company-link/by-contact/{contactId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/contact-company-link/link` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/contact-company-link/unlink` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |

## ContactOnboardingOtp

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/crm/contacts/onboarding/captcha` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## Deal

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/deal` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/deal` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `GET` | `/api/app/deal/board/{pipelineId}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `DELETE` | `/api/app/deal/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/deal/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/deal/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `POST` | `/api/app/deal/{id}/move-to-stage` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |

## Pipeline

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/app/pipeline` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `POST` | `/api/app/pipeline` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
| `DELETE` | `/api/app/pipeline/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `GET` | `/api/app/pipeline/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | none |
| `PUT` | `/api/app/pipeline/{id}` | authenticated cookie; Sufi Run uses loopback X-SufiRun-Secret, X-SufiRun-Email, and X-SufiRun-Phone | JSON body |
