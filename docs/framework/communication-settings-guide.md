# SufiCom provider settings

SufiCom sender settings use ABP `SettingDefinitionProvider` and `ISettingProvider`. Define names as constants. Encrypt secrets.

## Framework sender settings

`SufiComSettingDefinitionProvider` registers the keys listed in [SufiCom sender overview](communication-overview.md). SMTP password uses `isEncrypted: true`.

Set values through Setting Management, `ISettingManager`, or `appsettings.json`:

```json
{
  "Settings": {
    "SufiCom.Email.DefaultFromAddress": "noreply@example.com",
    "SufiCom.Email.Smtp.Host": "smtp.example.com",
    "SufiCom.Email.Smtp.Port": "587",
    "SufiCom.Email.Smtp.EnableSsl": "true",
    "SufiCom.Email.Smtp.UserName": "mailer",
    "SufiCom.Email.Smtp.Password": "use-a-secret-store"
  }
}
```

`DynamicEmailSender` treats an empty `SufiCom.Email.Smtp.Host` as "SMTP is not configured" and uses `NullEmailSender`.

## Custom provider settings

```csharp
public class ContosoSmsSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(
                "Contoso.Sms.ApiKey",
                defaultValue: string.Empty,
                isVisibleToClients: false,
                isEncrypted: true));
    }
}
```

Read the value with `ISettingProvider.GetOrNullAsync`. Do not hard-code credentials.

## SufiCom module provider configuration

The SufiCom module stores SMS and voice provider credentials through `ISmsProviderConfigurationAppService` and `IVoiceProviderConfigurationAppService`. Channel settings such as `SufiCom.Channel.Sms.ProviderCode` are listed in [SufiCom settings](../modules/com/settings.md).

OTP-capable channels share `OtpProviderSettingKeys`: `OtpTemplate`, purpose-specific templates, `OtpCodeParameterName`, and `OtpSenderNumber`.

## Related

- [Creating custom providers](communication-provider-guide.md)
- [Multi-tenancy](multi-tenancy.md)
- [Setting Management](../modules/setting-management/index.md)
