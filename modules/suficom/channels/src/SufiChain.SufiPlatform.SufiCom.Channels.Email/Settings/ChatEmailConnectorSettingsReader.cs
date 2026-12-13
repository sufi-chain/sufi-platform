using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Settings;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Settings;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;

public class EmailChannelConnectorSettingsReader : IEmailChannelConnectorSettingsReader, ITransientDependency
{
    protected ISettingProvider SettingProvider { get; }

    protected IFeatureChecker FeatureChecker { get; }

    protected IStringEncryptionService StringEncryptionService { get; }

    protected OwnedMailboxSettings OwnedMailbox { get; }

    protected ICurrentTenant CurrentTenant { get; }

    protected ILogger<EmailChannelConnectorSettingsReader> Logger { get; }

    protected ISettingManager? SettingManager { get; }

    public EmailChannelConnectorSettingsReader(
        ISettingProvider settingProvider,
        IFeatureChecker featureChecker,
        IStringEncryptionService stringEncryptionService,
        OwnedMailboxSettings ownedMailbox,
        ICurrentTenant currentTenant,
        ILogger<EmailChannelConnectorSettingsReader> logger,
        ISettingManager? settingManager = null)
    {
        SettingProvider = settingProvider;
        FeatureChecker = featureChecker;
        StringEncryptionService = stringEncryptionService;
        OwnedMailbox = ownedMailbox;
        CurrentTenant = currentTenant;
        Logger = logger;
        SettingManager = settingManager;
    }

    public virtual async Task<EmailChannelConnectorRuntimeSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        var usePlatformSmtp = await SettingProvider.IsTrueAsync(SufiComSettingNames.EmailChannel.UsePlatformSmtp);
        var settings = new EmailChannelConnectorRuntimeSettings
        {
            Enabled = await SettingProvider.IsTrueAsync(SufiComSettingNames.EmailChannel.Enabled),
            InboundEnabled = await OwnedMailbox.IsTrueAsync(SufiComSettingNames.EmailChannel.InboundEnabled),
            UsePlatformSmtp = usePlatformSmtp,
            ReplyToAddress = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.ReplyToAddress),
            InboundHost = await OwnedMailbox.GetAsync(SufiComSettingNames.EmailChannel.InboundHost),
            InboundPort = await OwnedMailbox.GetIntAsync(SufiComSettingNames.EmailChannel.InboundPort),
            InboundUseSsl = await OwnedMailbox.IsTrueAsync(SufiComSettingNames.EmailChannel.InboundUseSsl),
            InboundUserName = await OwnedMailbox.GetAsync(SufiComSettingNames.EmailChannel.InboundUserName)
        };

        if (Enum.TryParse<InboundEmailProtocol>(
                await OwnedMailbox.GetAsync(SufiComSettingNames.EmailChannel.InboundProtocol),
                out var protocol))
        {
            settings.InboundProtocol = protocol;
        }

        if (usePlatformSmtp)
        {
            settings.DefaultFromDisplayName = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.DefaultFromDisplayName);
            settings.DefaultFromAddress = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.DefaultFromAddress);
            settings.SmtpHost = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpHost);
            settings.SmtpPort = await SettingProvider.GetAsync<int>(SufiComSenderSettingNames.Email.SmtpPort);
            settings.SmtpUseSsl = await SettingProvider.IsTrueAsync(SufiComSenderSettingNames.Email.SmtpEnableSsl);
            settings.SmtpUseDefaultCredentials = await SettingProvider.IsTrueAsync(SufiComSenderSettingNames.Email.SmtpUseDefaultCredentials);
            settings.SmtpUserName = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpUserName);
            settings.SmtpDomain = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpDomain);
        }
        else
        {
            settings.DefaultFromAddress = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.DefaultFromAddress);
            settings.SmtpHost = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.SmtpHost);
            settings.SmtpPort = await SettingProvider.GetAsync<int>(SufiComSettingNames.EmailChannel.SmtpPort);
            settings.SmtpUseSsl = await SettingProvider.IsTrueAsync(SufiComSettingNames.EmailChannel.SmtpUseSsl);
            settings.SmtpUserName = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.SmtpUserName);
            settings.SmtpUseDefaultCredentials = false;
        }

        settings.DefaultFromDisplayName = await EmailFromDisplayName.ResolveAsync(
            settings.DefaultFromDisplayName,
            CurrentTenant,
            SettingManager);

        if (await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.EmailChannel))
        {
            settings.InboundPassword = UnwrapLegacy(await OwnedMailbox.GetAsync(SufiComSettingNames.EmailChannel.InboundPassword));
            settings.SmtpPassword = usePlatformSmtp
                ? await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpPassword)
                : UnwrapLegacy(await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.SmtpPassword));
        }
        else
        {
            settings.InboundChannelFeatureEnabled = false;
            Logger.LogInformation(
                "Chat inbound email polling is off because {Feature} is disabled. TenantId={TenantId}. SufiCom.Email.Enable does not gate inbound polling.",
                SufiComFeatures.Names.EmailChannel,
                CurrentTenant.Id);
        }

        if (CurrentTenant.Id != null && !settings.IsInboundConfigured)
        {
            Logger.LogInformation("Chat inbound email is not configured for tenant {TenantId}.", CurrentTenant.Id);
        }

        return settings;
    }

    protected virtual string? UnwrapLegacy(string? value)
    {
        return LegacyDoubleEncryptedSecret.Unwrap(value, cipher => StringEncryptionService.Decrypt(cipher));
    }
}
