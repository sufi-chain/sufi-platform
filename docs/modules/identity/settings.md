# Identity Settings

Setting names are defined in `IdentitySettingNames`. The prefix is `Sufi.Identity`.

## Sign-in and users

| Setting | Purpose |
| --- | --- |
| `Sufi.Identity.SignIn.RequireConfirmedEmail` | Require a confirmed email before sign-in |
| `Sufi.Identity.SignIn.RequireConfirmedPhoneNumber` | Require a confirmed phone number before sign-in |
| `Sufi.Identity.User.AllowedUserNameCharacters` | Allowed username characters |
| `Sufi.Identity.User.RequireUniqueEmail` | Require unique email addresses |

## Password, lockout, two-factor, tokens

Password keys live under `Sufi.Identity.Password.*`, including required length, character classes, history, and expiration. Lockout keys live under `Sufi.Identity.Lockout.*`. Two-factor keys live under `Sufi.Identity.TwoFactor.*`. Token lifetime keys live under `Sufi.Identity.Tokens.*`.

## Registration, OTP, captcha, external auth

| Area | Prefix |
| --- | --- |
| Registration | `Sufi.Identity.Registration.*` |
| OTP | `Sufi.Identity.Otp.*` |
| Captcha | `Sufi.Identity.Captcha.*` |
| External auth | `Sufi.Identity.ExternalAuth.Google.*`, `Microsoft.*`, `GitHub.*` |

Captcha secrets such as `Sufi.Identity.Captcha.Turnstile.SecretKey` and `Sufi.Identity.Captcha.Recaptcha.SecretKey` must stay out of source control.
