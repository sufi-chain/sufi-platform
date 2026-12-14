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

public interface ITicketEmailConnectorSettingsReader
{
    Task<TicketEmailConnectorRuntimeSettings> GetAsync(CancellationToken cancellationToken = default);
}

public class TicketEmailConnectorRuntimeSettings : EmailChannelConnectorRuntimeSettings
{
    public Guid? ProjectId { get; set; }
}

public class TicketEmailConnectorSettingsReader : ITicketEmailConnectorSettingsReader, ITransientDependency
{
    protected ISettingProvider SettingProvider { get; }
    protected IFeatureChecker FeatureChecker { get; }
    protected IStringEncryptionService StringEncryptionService { get; }

    protected OwnedMailboxSettings OwnedMailbox { get; }

    protected ICurrentTenant CurrentTenant { get; }

    protected ILogger<TicketEmailConnectorSettingsReader> Logger { get; }

    protected ISettingManager? SettingManager { get; }

    public TicketEmailConnectorSettingsReader(
        ISettingProvider settingProvider,
        IFeatureChecker featureChecker,
        IStringEncryptionService stringEncryptionService,
        OwnedMailboxSettings ownedMailbox,
        ICurrentTenant currentTenant,
        ILogger<TicketEmailConnectorSettingsReader> logger,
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

    public virtual async Task<TicketEmailConnectorRuntimeSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        var usePlatformSmtp = await SettingProvider.IsTrueAsync(SufiComSettingNames.TicketEmailChannel.UsePlatformSmtp);
        var settings = new TicketEmailConnectorRuntimeSettings
        {
            Enabled = await SettingProvider.IsTrueAsync(SufiComSettingNames.TicketEmailChannel.Enabled),
            InboundEnabled = await OwnedMailbox.IsTrueAsync(SufiComSettingNames.TicketEmailChannel.InboundEnabled),
            UsePlatformSmtp = usePlatformSmtp,
            ReplyToAddress = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.ReplyToAddress),
            InboundHost = await OwnedMailbox.GetAsync(SufiComSettingNames.TicketEmailChannel.InboundHost),
            InboundPort = await OwnedMailbox.GetIntAsync(SufiComSettingNames.TicketEmailChannel.InboundPort),
            InboundUseSsl = await OwnedMailbox.IsTrueAsync(SufiComSettingNames.TicketEmailChannel.InboundUseSsl),
            InboundUserName = await OwnedMailbox.GetAsync(SufiComSettingNames.TicketEmailChannel.InboundUserName)
        };

        if (Guid.TryParse(await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.ProjectId), out var projectId))
        {
            settings.ProjectId = projectId;
        }

        if (Enum.TryParse<InboundEmailProtocol>(
                await OwnedMailbox.GetAsync(SufiComSettingNames.TicketEmailChannel.InboundProtocol),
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
            settings.DefaultFromAddress = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.DefaultFromAddress);
            settings.SmtpHost = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.SmtpHost);
            settings.SmtpPort = await SettingProvider.GetAsync<int>(SufiComSettingNames.TicketEmailChannel.SmtpPort);
            settings.SmtpUseSsl = await SettingProvider.IsTrueAsync(SufiComSettingNames.TicketEmailChannel.SmtpUseSsl);
            settings.SmtpUserName = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.SmtpUserName);
            settings.SmtpUseDefaultCredentials = false;
        }

        settings.DefaultFromDisplayName = await EmailFromDisplayName.ResolveAsync(
            settings.DefaultFromDisplayName,
            CurrentTenant,
            SettingManager);

        if (await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.EmailChannel))
        {
            settings.InboundPassword = UnwrapLegacy(await OwnedMailbox.GetAsync(SufiComSettingNames.TicketEmailChannel.InboundPassword));
            settings.SmtpPassword = usePlatformSmtp
                ? await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpPassword)
                : UnwrapLegacy(await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.SmtpPassword));
        }
        else
        {
            settings.InboundChannelFeatureEnabled = false;
            Logger.LogInformation(
                "Ticket inbound email polling is off because {Feature} is disabled. TenantId={TenantId}. SufiCom.Email.Enable does not gate inbound polling.",
                SufiComFeatures.Names.EmailChannel,
                CurrentTenant.Id);
        }

        if (CurrentTenant.Id != null && !settings.IsInboundConfigured)
        {
            Logger.LogInformation("Ticket inbound email is not configured for tenant {TenantId}.", CurrentTenant.Id);
        }

        return settings;
    }

    protected virtual string? UnwrapLegacy(string? value)
    {
        return LegacyDoubleEncryptedSecret.Unwrap(value, cipher => StringEncryptionService.Decrypt(cipher));
    }
}
