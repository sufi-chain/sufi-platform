# Account API

Generated from the composition host Swagger document at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## Account

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/account/confirm-email` | anonymous or cookie | JSON body |
| `POST` | `/api/account/confirm-phone` | anonymous or cookie | JSON body |
| `GET` | `/api/account/phone-confirmation-state` | anonymous or cookie | none |
| `POST` | `/api/account/register` | anonymous or cookie | JSON body |
| `POST` | `/api/account/reset-password` | anonymous or cookie | JSON body |
| `POST` | `/api/account/send-email-confirmation-token` | anonymous or cookie | JSON body |
| `POST` | `/api/account/send-password-reset-code` | anonymous or cookie | JSON body |
| `POST` | `/api/account/send-phone-confirmation-code` | anonymous or cookie | JSON body |
| `POST` | `/api/account/verify-email-confirmation-token` | anonymous or cookie | JSON body |
| `POST` | `/api/account/verify-password-reset-token` | anonymous or cookie | JSON body |

## AccountOtp

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/account/otp/options` | anonymous or cookie | none |
| `POST` | `/api/account/otp/register` | anonymous or cookie | JSON body |
| `POST` | `/api/account/otp/send-login` | anonymous or cookie | JSON body |
| `POST` | `/api/account/otp/send-registration` | anonymous or cookie | JSON body |
| `POST` | `/api/account/otp/verify-login` | anonymous or cookie | JSON body |
| `POST` | `/api/account/otp/verify-registration` | anonymous or cookie | JSON body |

## AccountTwoFactor

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/account/two-factor/authenticator-setup` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/account/two-factor/complete-login` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/account/two-factor/disable` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/account/two-factor/enable` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/account/two-factor/info` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/account/two-factor/login-options` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/account/two-factor/post-login-redirect` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/account/two-factor/recovery-codes` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/account/two-factor/send-code` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## Captcha

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/account/captcha/challenge` | anonymous or cookie | none |
| `GET` | `/api/account/captcha/options` | anonymous or cookie | none |

## DynamicClaims

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/account/dynamic-claims/refresh` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## IdentityLinkUser

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/account/link-user` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/account/link-user/generate-link-login-token` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/account/link-user/generate-link-token` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/account/link-user/is-linked` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/account/link-user/link` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/account/link-user/unlink` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/account/link-user/verify-link-login-token` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/account/link-user/verify-link-token` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## Profile

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/account/my-profile` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/account/my-profile` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/account/my-profile/change-password` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
