using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.SufiCom.Settings;
using Volo.Abp;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

[RequiresFeature(SufiComFeatures.Names.Enable)]
[Authorize(SufiComPermissions.Admin.Configuration.Manage)]
public class TicketEmailConfigurationAppService : SufiApplicationService, ITicketEmailConfigurationAppService
{
    protected ISettingManager SettingManager { get; }
    protected IStringLocalizer<SufiComResource> Localizer { get; }

    public TicketEmailConfigurationAppService(
        ISettingManager settingManager,
        IStringLocalizer<SufiComResource> localizer)
    {
        SettingManager = settingManager;
        Localizer = localizer;
    }

    public virtual async Task<TicketEmailConfigurationDto> GetAsync()
    {
        await CheckFeatureAsync();

        var inboundPassword = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.InboundPassword);
        var usePlatformSmtp = await SettingProvider.IsTrueAsync(SufiComSettingNames.TicketEmailChannel.UsePlatformSmtp);
        var platformSmtpHost = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpHost);
        var platformSmtpPort = await SettingProvider.GetAsync<int>(SufiComSenderSettingNames.Email.SmtpPort);
        var platformFromAddress = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.DefaultFromAddress);

        var channelSmtpHost = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.SmtpHost);
        var channelSmtpPort = await SettingProvider.GetAsync<int>(SufiComSettingNames.TicketEmailChannel.SmtpPort);
        var channelFromAddress = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.DefaultFromAddress);
        var channelSmtpPassword = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.SmtpPassword);

        var dto = new TicketEmailConfigurationDto
        {
            Enabled = await SettingProvider.IsTrueAsync(SufiComSettingNames.TicketEmailChannel.Enabled),
            InboundEnabled = await SettingProvider.IsTrueAsync(SufiComSettingNames.TicketEmailChannel.InboundEnabled),
            UsePlatformSmtp = usePlatformSmtp,
            PlatformSmtpConfigured = !platformSmtpHost.IsNullOrWhiteSpace()
                                     && platformSmtpPort > 0
                                     && !platformFromAddress.IsNullOrWhiteSpace(),
            EffectiveSmtpHost = usePlatformSmtp ? platformSmtpHost : channelSmtpHost,
            EffectiveSmtpPort = usePlatformSmtp ? platformSmtpPort : channelSmtpPort,
            EffectiveFromAddress = usePlatformSmtp ? platformFromAddress : channelFromAddress,
            DefaultFromAddress = channelFromAddress,
            ReplyToAddress = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.ReplyToAddress),
            InboundHost = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.InboundHost),
            InboundPort = await SettingProvider.GetAsync<int>(SufiComSettingNames.TicketEmailChannel.InboundPort),
            InboundUseSsl = await SettingProvider.IsTrueAsync(SufiComSettingNames.TicketEmailChannel.InboundUseSsl),
            InboundUserName = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.InboundUserName),
            HasInboundPassword = !inboundPassword.IsNullOrWhiteSpace(),
            SmtpHost = channelSmtpHost,
            SmtpPort = channelSmtpPort > 0 ? channelSmtpPort : 587,
            SmtpUseSsl = await SettingProvider.IsTrueAsync(SufiComSettingNames.TicketEmailChannel.SmtpUseSsl),
            SmtpUserName = await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.SmtpUserName),
            HasSmtpPassword = !channelSmtpPassword.IsNullOrWhiteSpace()
        };

        if (Guid.TryParse(await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.ProjectId), out var projectId))
        {
            dto.ProjectId = projectId;
        }

        if (Enum.TryParse<InboundEmailProtocol>(
                await SettingProvider.GetOrNullAsync(SufiComSettingNames.TicketEmailChannel.InboundProtocol),
                out var protocol))
        {
            dto.InboundProtocol = protocol;
        }

        return dto;
    }

    public virtual async Task UpdateAsync(UpdateTicketEmailConfigurationInput input)
    {
        await CheckFeatureAsync();
        Validate(input);

        await SetBoolAsync(SufiComSettingNames.TicketEmailChannel.Enabled, input.Enabled);
        await SetBoolAsync(SufiComSettingNames.TicketEmailChannel.InboundEnabled, input.InboundEnabled);
        await SetBoolAsync(SufiComSettingNames.TicketEmailChannel.UsePlatformSmtp, input.UsePlatformSmtp);
        await SetAsync(SufiComSettingNames.TicketEmailChannel.DefaultFromAddress, input.DefaultFromAddress);
        await SetAsync(SufiComSettingNames.TicketEmailChannel.ReplyToAddress, input.ReplyToAddress);
        await SetAsync(SufiComSettingNames.TicketEmailChannel.ProjectId, input.ProjectId?.ToString("D"));
        await SetAsync(SufiComSettingNames.TicketEmailChannel.InboundProtocol, input.InboundProtocol.ToString());
        await SetAsync(SufiComSettingNames.TicketEmailChannel.InboundHost, input.InboundHost);
        await SetIntAsync(SufiComSettingNames.TicketEmailChannel.InboundPort, input.InboundPort);
        await SetBoolAsync(SufiComSettingNames.TicketEmailChannel.InboundUseSsl, input.InboundUseSsl);
        await SetAsync(SufiComSettingNames.TicketEmailChannel.InboundUserName, input.InboundUserName);

        if (!input.InboundPassword.IsNullOrWhiteSpace())
        {
            await SetAsync(SufiComSettingNames.TicketEmailChannel.InboundPassword, input.InboundPassword);
        }

        if (!input.UsePlatformSmtp)
        {
            await SetAsync(SufiComSettingNames.TicketEmailChannel.SmtpHost, input.SmtpHost);
            await SetIntAsync(SufiComSettingNames.TicketEmailChannel.SmtpPort, input.SmtpPort);
            await SetBoolAsync(SufiComSettingNames.TicketEmailChannel.SmtpUseSsl, input.SmtpUseSsl);
            await SetAsync(SufiComSettingNames.TicketEmailChannel.SmtpUserName, input.SmtpUserName);
            if (!input.SmtpPassword.IsNullOrWhiteSpace())
            {
                await SetAsync(SufiComSettingNames.TicketEmailChannel.SmtpPassword, input.SmtpPassword);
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
            Logger.LogWarning(exception, "Ticket email channel connection test failed.");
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

    protected virtual void Validate(UpdateTicketEmailConfigurationInput input)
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

    protected virtual Task SetIntAsync(string name, int value) => SetAsync(name, value.ToString());

    protected virtual Task SetBoolAsync(string name, bool value) =>
        SetAsync(name, value.ToString().ToLowerInvariant());

    protected virtual Task SetAsync(string name, string? value) =>
        SettingManager.SetForTenantOrGlobalAsync(CurrentTenant.Id, name, value);
}
