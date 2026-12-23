# SufiCom sender overview

Sufi Platform sends email, SMS, and voice through `SufiChain.SufiPlatform.SufiCom` and `SufiChain.SufiPlatform.SufiCom.Abstractions`. Application code injects `IEmailSender`, `ISmsSender`, or `IVoiceCallSender`. Provider packages replace the default senders.

The SufiCom module under `modules/com` adds inbox, chat, channels, templates, and provider configuration UI. This page covers the framework senders.

## Packages

| Package | Role |
| --- | --- |
| `SufiChain.SufiPlatform.SufiCom.Abstractions` | Sender contracts, setting names, OTP and channel contracts |
| `SufiChain.SufiPlatform.SufiCom` | SMTP email, null SMS/voice senders, background jobs, setting definitions |

`SufiComModule` depends on ABP background jobs, event bus, settings, localization, virtual file system, and `SufiTextTemplatingModule`.

## Email

`SufiComModule` registers `DynamicEmailSender` as `IEmailSender`.

- When `SufiCom.Email.Smtp.Host` is empty, sends go to `NullEmailSender`, which logs and does not deliver.
- When the SMTP host is set, sends go to `SmtpEmailSender`.

Inject `IEmailSender` and call `SendAsync` or `QueueAsync`. `QueueAsync` enqueues `BackgroundEmailSendingJob`. OTP and other immediate sends should use `SendAsync`.

```csharp
using SufiChain.SufiPlatform.SufiCom.Email;

await _emailSender.SendAsync(
    to: input.Email,
    subject: "Welcome",
    body: "<p>Thank you for registering.</p>",
    isBodyHtml: true);
```

Render a body with `ITemplateRenderer` first when the content comes from a template. See [Text templating](text-templating-overview.md).

## SMS and voice

`NullSmsSender` and `NullVoiceCallSender` are the fallbacks. They log and complete without contacting a gateway.

Shipped provider packages live under `modules/com/providers`:

- `SufiChain.SufiPlatform.SufiCom.Providers.Sms.Kavenegar`
- `SufiChain.SufiPlatform.SufiCom.Providers.Sms.IdehPardazan`
- `SufiChain.SufiPlatform.SufiCom.Providers.Voice.Kavenegar`

The CLI key `com-providers` installs those packages. Configure provider credentials in the SufiCom provider UI. OTP sends use `SendOtpAsync` and are not queued, so the code is not stored in background-job arguments.

```csharp
using SufiChain.SufiPlatform.SufiCom.Sms;

await _smsSender.SendAsync("+989121234567", "Your verification code is 123456");
```

A completed `NullSmsSender.SendAsync` call is not delivery.

## Sender settings

These keys are defined by `SufiComSettingDefinitionProvider` in the framework package:

| Setting | Default |
| --- | --- |
| `SufiCom.Email.DefaultFromAddress` | `noreply@example.com` |
| `SufiCom.Email.DefaultFromDisplayName` | `Sufi Platform` |
| `SufiCom.Email.Smtp.Host` | empty |
| `SufiCom.Email.Smtp.Port` | `25` |
| `SufiCom.Email.Smtp.UserName` | empty |
| `SufiCom.Email.Smtp.Password` | empty, encrypted |
| `SufiCom.Email.Smtp.Domain` | empty |
| `SufiCom.Email.Smtp.EnableSsl` | `false` |
| `SufiCom.Email.Smtp.UseDefaultCredentials` | `true` |
| `SufiCom.Sms.DefaultFromNumber` | empty |
| `SufiCom.Sms.ProviderName` | empty |
| `SufiCom.VoiceCall.DefaultFromNumber` | empty |
| `SufiCom.VoiceCall.DefaultLanguage` | `en-US` |
| `SufiCom.VoiceCall.DefaultVoiceGender` | `Female` |
| `SufiCom.VoiceCall.ProviderName` | empty |

Keep SMTP passwords and provider API keys out of source control. Prefer Setting Management or a secret store.

Channel and chat settings for the SufiCom module are listed in [SufiCom settings](../modules/com/settings.md).

## Next steps

- [Creating custom providers](communication-provider-guide.md)
- [Provider settings](communication-settings-guide.md)
- [Text templating](text-templating-overview.md)
- [SufiCom module](../modules/com/index.md)
