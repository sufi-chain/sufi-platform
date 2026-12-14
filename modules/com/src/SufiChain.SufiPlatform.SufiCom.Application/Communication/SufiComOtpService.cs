using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Routes one-time passwords to the configured provider's transactional OTP API.
/// Deliberately not an application service so OTP sending is never exposed as an HTTP endpoint.
/// </summary>
public class SufiComOtpService : ITransientDependency, IUnitOfWorkEnabled
{
    public const string AuditSource = "SufiCom.Otp";

    public const string AuditCategory = "Otp";

    public const string MaskedCode = "******";

    protected SmsProviderFactory SmsProviderFactory { get; }

    protected VoiceProviderFactory VoiceProviderFactory { get; }

    protected ChannelMessageAuditManager AuditManager { get; }

    protected IFeatureChecker FeatureChecker { get; }

    protected ICurrentTenant CurrentTenant { get; }

    protected ILogger<SufiComOtpService> Logger { get; }

    protected IStringLocalizer<SufiComResource> L { get; }

    public SufiComOtpService(
        SmsProviderFactory smsProviderFactory,
        VoiceProviderFactory voiceProviderFactory,
        ChannelMessageAuditManager auditManager,
        IFeatureChecker featureChecker,
        ICurrentTenant currentTenant,
        ILogger<SufiComOtpService> logger,
        IStringLocalizer<SufiComResource> localizer)
    {
        SmsProviderFactory = smsProviderFactory;
        VoiceProviderFactory = voiceProviderFactory;
        AuditManager = auditManager;
        FeatureChecker = featureChecker;
        CurrentTenant = currentTenant;
        Logger = logger;
        L = localizer;
    }

    [UnitOfWork]
    public virtual async Task<Guid> SendSmsAsync(OtpMessage message)
    {
        await CheckFeatureEnabledAsync(SufiComFeatures.Names.Enable);
        await CheckFeatureEnabledAsync(SufiComFeatures.Names.Sms);

        var resolved = await SmsProviderFactory.TryGetConfiguredProviderAsync();
        if (resolved.Provider == null)
        {
            return await FailMissingProviderAsync(
                NotificationChannels.Sms,
                message,
                resolved.ConfiguredProviderCode,
                resolved.ErrorCode);
        }

        var provider = resolved.Provider;
        var otpProvider = provider as ISmsOtpChannel;
        var audit = await CreateAuditAsync(NotificationChannels.Sms, message, provider.ProviderCode);

        var configurationError = otpProvider?.GetOtpConfigurationError();
        if (configurationError != null)
        {
            await FailOtpRouteNotConfiguredAsync(audit, provider.ProviderCode, configurationError);
            return audit.Id;
        }

        SmsDeliveryResult result;
        try
        {
            audit = await AuditManager.ApplyStateChangeAsync(audit, x => x.MarkSending());

            result = otpProvider != null
                ? await otpProvider.SendOtpAsync(message)
                : await provider.SendAsync(ToPlainSms(message));

            if (!result.Success && result.IsTransientFailure)
            {
                Logger.LogWarning(
                    "Transient OTP SMS failure via {Provider}; retrying once. Status={Status}",
                    provider.ProviderCode,
                    result.StatusCode);

                result = otpProvider != null
                    ? await otpProvider.SendOtpAsync(message)
                    : await provider.SendAsync(ToPlainSms(message));
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(
                "Exception sending OTP SMS via {Provider}. ExceptionType={ExceptionType}",
                provider.ProviderCode,
                ex.GetType().Name);
            await AuditManager.ApplyStateChangeAsync(audit, x => x.MarkFailed(L["Communication:ProviderRequestFailed"]));
            return audit.Id;
        }

        await CompleteAsync(audit, provider.ProviderCode, message.Phone, result.Success, result.ExternalId, result.ErrorMessage);
        return audit.Id;
    }

    [UnitOfWork]
    public virtual async Task<Guid> SendVoiceAsync(OtpMessage message)
    {
        await CheckFeatureEnabledAsync(SufiComFeatures.Names.Enable);
        await CheckFeatureEnabledAsync(SufiComFeatures.Names.Voice);

        IVoiceChannel provider;
        try
        {
            provider = await VoiceProviderFactory.GetConfiguredProviderAsync();
        }
        catch (BusinessException ex) when (
            ex.Code == SufiComDomainErrorCodes.ProviderNotInstalled ||
            ex.Code == SufiComDomainErrorCodes.NoProviderConfigured)
        {
            var missingCode = ex.Data.Contains("ProviderCode")
                ? ex.Data["ProviderCode"]?.ToString()
                : null;
            return await FailMissingProviderAsync(
                NotificationChannels.Voice,
                message,
                missingCode,
                ex.Code);
        }

        var otpProvider = provider as IVoiceOtpChannel;
        var audit = await CreateAuditAsync(NotificationChannels.Voice, message, provider.ProviderCode);

        var configurationError = otpProvider?.GetOtpConfigurationError();
        if (configurationError != null)
        {
            await FailOtpRouteNotConfiguredAsync(audit, provider.ProviderCode, configurationError);
            return audit.Id;
        }

        VoiceCallDeliveryResult result;
        try
        {
            audit = await AuditManager.ApplyStateChangeAsync(audit, x => x.MarkSending());

            result = otpProvider != null
                ? await otpProvider.SendOtpAsync(message)
                : await provider.SendAsync(ToPlainVoice(message));

            if (!result.Success && result.IsTransientFailure)
            {
                Logger.LogWarning(
                    "Transient OTP call failure via {Provider}; retrying once. Status={Status}",
                    provider.ProviderCode,
                    result.StatusCode);

                result = otpProvider != null
                    ? await otpProvider.SendOtpAsync(message)
                    : await provider.SendAsync(ToPlainVoice(message));
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(
                "Exception placing OTP call via {Provider}. ExceptionType={ExceptionType}",
                provider.ProviderCode,
                ex.GetType().Name);
            await AuditManager.ApplyStateChangeAsync(audit, x => x.MarkFailed(L["Communication:ProviderRequestFailed"]));
            return audit.Id;
        }

        await CompleteAsync(audit, provider.ProviderCode, message.Phone, result.Success, result.ExternalId, result.ErrorMessage);
        return audit.Id;
    }

    /// <summary>
    /// Replaces every occurrence of the code so audit records and logs never contain a usable OTP.
    /// </summary>
    public static string MaskCode(string content, string code)
    {
        if (string.IsNullOrEmpty(content) || string.IsNullOrEmpty(code))
        {
            return content;
        }

        return content.Replace(code, MaskedCode);
    }

    protected virtual Task<ChannelMessageAudit> CreateAuditAsync(
        NotificationChannels channel,
        OtpMessage message,
        string providerCode)
    {
        return AuditManager.CreateQueuedAsync(
            Guid.NewGuid(),
            channel,
            message.TenantId ?? CurrentTenant.Id,
            recipientAddress: message.Phone,
            source: AuditSource,
            category: AuditCategory,
            templateKey: message.Purpose,
            culture: message.Culture,
            renderedContent: MaskCode(message.Content, message.Code),
            providerCode: providerCode,
            priority: MessagePriority.Urgent);
    }

    /// <summary>
    /// Records the failure without throwing: the caller must not learn whether the recipient exists,
    /// and OTP-capable providers never fall back to the plain-text route.
    /// </summary>
    protected virtual async Task FailOtpRouteNotConfiguredAsync(
        ChannelMessageAudit audit,
        string providerCode,
        string configurationError)
    {
        var reason = L[SufiComDomainErrorCodes.OtpRouteNotConfigured].Value + " " + L[configurationError].Value;
        await AuditManager.ApplyStateChangeAsync(audit, x => x.MarkFailed(reason));

        Logger.LogError(
            "OTP route of provider {Provider} is not configured: {Reason}. Plain-text fallback is disabled for OTP-capable providers.",
            providerCode,
            configurationError);
    }

    /// <summary>
    /// Soft-fail when the saved provider setting points at a module that is not in the host
    /// (for example a commercial SMS OTP provider on an OSS-only install).
    /// Logs the provider name only — never phone or OTP code.
    /// </summary>
    protected virtual async Task<Guid> FailMissingProviderAsync(
        NotificationChannels channel,
        OtpMessage message,
        string? configuredProviderCode,
        string? errorCode)
    {
        var providerLabel = string.IsNullOrWhiteSpace(configuredProviderCode)
            ? "(none)"
            : configuredProviderCode;

        Logger.LogWarning(
            "Configured OTP provider {Provider} is not available ({ErrorCode}).",
            providerLabel,
            errorCode ?? SufiComDomainErrorCodes.NoProviderConfigured);

        var audit = await CreateAuditAsync(channel, message, providerLabel);
        var reason = string.IsNullOrWhiteSpace(configuredProviderCode)
            ? L["Communication:NoSmsProviderConfigured"].Value
            : L[SufiComDomainErrorCodes.OtpProviderNotInstalled, configuredProviderCode].Value;
        await AuditManager.ApplyStateChangeAsync(audit, x => x.MarkFailed(reason));
        return audit.Id;
    }

    protected virtual async Task CompleteAsync(
        ChannelMessageAudit audit,
        string providerCode,
        string phone,
        bool success,
        string? externalId,
        string? errorMessage)
    {
        if (success)
        {
            await AuditManager.ApplyStateChangeAsync(audit, x => x.MarkSent(externalId));
            Logger.LogInformation(
                "OTP sent via {Provider} to {Phone}, AuditId={AuditId}, ExternalId={ExternalId}",
                providerCode,
                phone,
                audit.Id,
                externalId);
            return;
        }

        var reason = OtpFailureMessages.Localize(L, errorMessage);
        await AuditManager.ApplyStateChangeAsync(audit, x => x.MarkFailed(reason));
        Logger.LogError(
            "OTP send failed via {Provider} to {Phone}. Reason={Reason}",
            providerCode,
            phone,
            reason);
    }

    protected virtual async Task CheckFeatureEnabledAsync(string featureName)
    {
        if (!await FeatureChecker.IsEnabledAsync(featureName))
        {
            throw new BusinessException(SufiComDomainErrorCodes.FeatureDisabled)
                .WithData("Feature", featureName);
        }
    }

    private static SmsMessage ToPlainSms(OtpMessage message)
    {
        return new SmsMessage
        {
            Phone = message.Phone,
            Content = message.Content,
            Priority = MessagePriority.Urgent,
            TenantId = message.TenantId
        };
    }

    private static VoiceCallMessage ToPlainVoice(OtpMessage message)
    {
        return new VoiceCallMessage
        {
            Phone = message.Phone,
            Content = message.Content,
            Priority = MessagePriority.Urgent,
            TenantId = message.TenantId
        };
    }
}
