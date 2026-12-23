using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.SufiCom.Settings;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp;
using Volo.Abp.Settings;
using Microsoft.Extensions.Logging;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

[RequiresFeature(SufiComFeatures.Names.Enable)]
[Authorize(SufiComPermissions.Admin.Configuration.Manage)]
public class EmailChannelConfigurationAppService : SufiApplicationService, IEmailChannelConfigurationAppService
{
    protected ISettingManager SettingManager { get; }
    protected ChannelProviderSettingEncryption SettingEncryption { get; }
    protected IStringLocalizer<SufiComResource> Localizer { get; }

    public EmailChannelConfigurationAppService(
        ISettingManager settingManager,
        ChannelProviderSettingEncryption settingEncryption,
        IStringLocalizer<SufiComResource> localizer)
    {
        SettingManager = settingManager;
        SettingEncryption = settingEncryption;
        Localizer = localizer;
    }

    public virtual async Task<EmailChannelConfigurationDto> GetAsync()
    {
        await CheckFeatureAsync();

        var inboundPassword = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.InboundPassword);
        var usePlatformSmtp = await SettingProvider.IsTrueAsync(SufiComSettingNames.EmailChannel.UsePlatformSmtp);
        var platformSmtpHost = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpHost);
        var platformSmtpPort = await SettingProvider.GetAsync<int>(SufiComSenderSettingNames.Email.SmtpPort);
        var platformFromAddress = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.DefaultFromAddress);
        var platformSmtpPassword = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpPassword);

        var channelSmtpHost = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.SmtpHost);
        var channelSmtpPort = await SettingProvider.GetAsync<int>(SufiComSettingNames.EmailChannel.SmtpPort);
        var channelFromAddress = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.DefaultFromAddress);
        var channelSmtpPassword = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.SmtpPassword);

        var effectiveHost = usePlatformSmtp ? platformSmtpHost : channelSmtpHost;
        var effectivePort = usePlatformSmtp ? platformSmtpPort : channelSmtpPort;
        var effectiveFrom = usePlatformSmtp ? platformFromAddress : channelFromAddress;

        var dto = new EmailChannelConfigurationDto
        {
            Enabled = await SettingProvider.IsTrueAsync(SufiComSettingNames.EmailChannel.Enabled),
            InboundEnabled = await SettingProvider.IsTrueAsync(SufiComSettingNames.EmailChannel.InboundEnabled),
            UsePlatformSmtp = usePlatformSmtp,
            PlatformSmtpConfigured = !platformSmtpHost.IsNullOrWhiteSpace()
                                     && platformSmtpPort > 0
                                     && !platformFromAddress.IsNullOrWhiteSpace(),
            EffectiveSmtpHost = effectiveHost,
            EffectiveSmtpPort = effectivePort,
            EffectiveFromAddress = effectiveFrom,
            DefaultFromAddress = channelFromAddress,
            ReplyToAddress = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.ReplyToAddress),
            InboundHost = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.InboundHost),
            InboundPort = await SettingProvider.GetAsync<int>(SufiComSettingNames.EmailChannel.InboundPort),
            InboundUseSsl = await SettingProvider.IsTrueAsync(SufiComSettingNames.EmailChannel.InboundUseSsl),
            InboundUserName = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.InboundUserName),
            HasInboundPassword = !inboundPassword.IsNullOrWhiteSpace(),
            SmtpHost = channelSmtpHost,
            SmtpPort = channelSmtpPort > 0 ? channelSmtpPort : 587,
            SmtpUseSsl = await SettingProvider.IsTrueAsync(SufiComSettingNames.EmailChannel.SmtpUseSsl),
            SmtpUserName = await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.SmtpUserName),
            HasSmtpPassword = !channelSmtpPassword.IsNullOrWhiteSpace()
        };

        if (Enum.TryParse<InboundEmailProtocol>(
                await SettingProvider.GetOrNullAsync(SufiComSettingNames.EmailChannel.InboundProtocol),
                out var protocol))
        {
            dto.InboundProtocol = protocol;
        }

        return dto;
    }

    public virtual async Task UpdateAsync(UpdateEmailChannelConfigurationInput input)
    {
        await CheckFeatureAsync();
        Validate(input);

        await SetBoolAsync(SufiComSettingNames.EmailChannel.Enabled, input.Enabled);
        await SetBoolAsync(SufiComSettingNames.EmailChannel.InboundEnabled, input.InboundEnabled);
        await SetBoolAsync(SufiComSettingNames.EmailChannel.UsePlatformSmtp, input.UsePlatformSmtp);
        await SetAsync(SufiComSettingNames.EmailChannel.DefaultFromAddress, input.DefaultFromAddress);
        await SetAsync(SufiComSettingNames.EmailChannel.ReplyToAddress, input.ReplyToAddress);
        await SetAsync(SufiComSettingNames.EmailChannel.InboundProtocol, input.InboundProtocol.ToString());
        await SetAsync(SufiComSettingNames.EmailChannel.InboundHost, input.InboundHost);
        await SetIntAsync(SufiComSettingNames.EmailChannel.InboundPort, input.InboundPort);
        await SetBoolAsync(SufiComSettingNames.EmailChannel.InboundUseSsl, input.InboundUseSsl);
        await SetAsync(SufiComSettingNames.EmailChannel.InboundUserName, input.InboundUserName);

        if (!input.InboundPassword.IsNullOrWhiteSpace())
        {
            await SetAsync(
                SufiComSettingNames.EmailChannel.InboundPassword,
                input.InboundPassword);
        }

        if (!input.UsePlatformSmtp)
        {
            await SetAsync(SufiComSettingNames.EmailChannel.SmtpHost, input.SmtpHost);
            await SetIntAsync(SufiComSettingNames.EmailChannel.SmtpPort, input.SmtpPort);
            await SetBoolAsync(SufiComSettingNames.EmailChannel.SmtpUseSsl, input.SmtpUseSsl);
            await SetAsync(SufiComSettingNames.EmailChannel.SmtpUserName, input.SmtpUserName);
            if (!input.SmtpPassword.IsNullOrWhiteSpace())
            {
                await SetAsync(SufiComSettingNames.EmailChannel.SmtpPassword, input.SmtpPassword);
            }
        }
    }

    [Authorize(SufiComPermissions.Admin.Configuration.Test)]
    public virtual async Task<EmailChannelTestResultDto> TestOutboundAsync(TestOutboundEmailChannelInput input)
    {
        await CheckFeatureAsync();

        return await RunTestAsync(
            tester => tester.TestOutboundAsync(input.RecipientAddress),
            "EmailConnector:TestOutboundSuccess",
            "EmailConnector:TestOutboundFailed");
    }

    [Authorize(SufiComPermissions.Admin.Configuration.Test)]
    public virtual async Task<EmailChannelTestResultDto> TestInboundAsync()
    {
        await CheckFeatureAsync();

        return await RunTestAsync(
            tester => tester.TestInboundAsync(),
            "EmailConnector:TestInboundSuccess",
            "EmailConnector:TestInboundFailed");
    }

    protected virtual async Task<EmailChannelTestResultDto> RunTestAsync(
        Func<IEmailChannelConnectionTester, Task> test,
        string successLocalizationKey,
        string failureLocalizationKey)
    {
        var tester = LazyServiceProvider.GetService<IEmailChannelConnectionTester>();
        if (tester == null)
        {
            return new EmailChannelTestResultDto
            {
                Success = false,
                Message = Localizer[failureLocalizationKey],
                Details = Localizer["EmailConnector:TesterUnavailable"],
                TestedAt = Clock.Now
            };
        }

        try
        {
            await test(tester);
            return new EmailChannelTestResultDto
            {
                Success = true,
                Message = Localizer[successLocalizationKey],
                TestedAt = Clock.Now
            };
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Email channel connection test failed.");
            return new EmailChannelTestResultDto
            {
                Success = false,
                Message = Localizer[failureLocalizationKey],
                Details = Localizer[failureLocalizationKey],
                TestedAt = Clock.Now
            };
        }
    }

    protected virtual async Task CheckFeatureAsync()
    {
        if (!await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.EmailChannel))
        {
            throw new BusinessException(SufiComDomainErrorCodes.EmailChannelDisabled);
        }
    }

    protected virtual void Validate(UpdateEmailChannelConfigurationInput input)
    {
        if (!input.UsePlatformSmtp && input.Enabled)
        {
            if (input.DefaultFromAddress.IsNullOrWhiteSpace() ||
                input.SmtpHost.IsNullOrWhiteSpace() ||
                input.SmtpPort is < 1 or > 65535)
            {
                throw new BusinessException(SufiComDomainErrorCodes.InvalidEmailChannelConfiguration)
                    .WithData("Section", "Smtp");
            }
        }

        if (!input.InboundEnabled)
        {
            return;
        }

        if (!input.Enabled ||
            input.InboundProtocol == InboundEmailProtocol.None ||
            input.InboundHost.IsNullOrWhiteSpace() ||
            input.InboundPort is < 1 or > 65535 ||
            input.InboundUserName.IsNullOrWhiteSpace())
        {
            throw new BusinessException(SufiComDomainErrorCodes.InvalidEmailChannelConfiguration)
                .WithData("Section", "Inbound");
        }
    }

    protected virtual Task SetIntAsync(string name, int value)
    {
        return SetAsync(name, value.ToString());
    }

    protected virtual Task SetBoolAsync(string name, bool value)
    {
        return SetAsync(name, value.ToString().ToLowerInvariant());
    }

    protected virtual Task SetAsync(string name, string? value)
    {
        return SettingManager.SetForTenantOrGlobalAsync(CurrentTenant.Id, name, value);
    }
}
