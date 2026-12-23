# Creating SufiCom providers

Use this page when you need a custom email, SMS, or voice provider. Shipped SMS and voice providers are Kavenegar and IdehPardazan under `modules/com/providers`. This repository does not ship Twilio or SendGrid packages.

## What a provider implements

A custom provider:

1. Implements `IEmailSender`, `ISmsSender`, or `IVoiceCallSender`, or the channel contracts `ISmsChannel` / `IVoiceChannel` used by SufiCom.
2. Registers itself so it replaces `NullSmsSender`, `NullVoiceCallSender`, or the SMTP email sender.
3. Reads credentials from ABP settings or from the SufiCom provider configuration store.
4. Optionally contributes settings UI.

Keep callers on `IEmailSender`, `ISmsSender`, and `IVoiceCallSender`. Do not leak provider SDK types into application services.

## Custom SMS sender

Inherit `SmsSenderBase` so `QueueAsync` and `SendOtpAsync` stay available. Implement `SendSmsAsync`.

```csharp
using SufiChain.SufiPlatform.SufiCom.Sms;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(ISmsSender))]
public class ContosoSmsSender : SmsSenderBase, ITransientDependency
{
    private readonly ISettingProvider _settingProvider;

    public ContosoSmsSender(
        IBackgroundJobManager backgroundJobManager,
        ISettingProvider settingProvider)
        : base(backgroundJobManager)
    {
        _settingProvider = settingProvider;
    }

    protected override async Task SendSmsAsync(string phoneNumber, string message, string? from)
    {
        var apiKey = await _settingProvider.GetOrNullAsync("Contoso.Sms.ApiKey");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Logger.LogWarning("Contoso SMS is not configured.");
            return;
        }

        // Call the provider API here.
    }
}
```

`SendOtpAsync` on `SmsSenderBase` currently forwards to `SendSmsAsync`. A channel that must use a provider OTP template should implement `ISmsOtpChannel` and send immediately. OTP messages are never queued.

## Custom voice sender

Inherit `VoiceCallSenderBase` and implement the provider call. Reject a non-numeric provider call id before treating a status lookup as a transport failure.

## Custom email sender

Replace `IEmailSender` only when SMTP is not enough. Keep `SendAsync` and `QueueAsync`. Queueing uses `BackgroundEmailSendingJob`.

## Shipped Kavenegar SMS channel

`KavenegarSmsChannel` implements `ISmsOtpChannel`. `Configure` requires `ApiKey` and `SenderNumber`. OTP uses Verify Lookup with an approved template from `OtpProviderSettingKeys`.

Depend on `SufiComProvidersSmsKavenegarModule` from the host that should send through Kavenegar.

## Settings

Define setting names as constants. Encrypt secrets with `isEncrypted: true`. Read values with `ISettingProvider`. See [Provider settings](communication-settings-guide.md) and [manage settings](https://abp.io).

## Next steps

- [SufiCom sender overview](communication-overview.md)
- [SufiCom module](../modules/com/index.md)
- [SufiCom extending](../modules/com/extending.md)
