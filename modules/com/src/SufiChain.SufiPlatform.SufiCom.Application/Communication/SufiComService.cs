using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.Features;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Generic communication service that records unified channel message audits.
/// </summary>
[RequiresFeature(SufiComFeatures.Names.Enable)]
public class SufiComService : SufiApplicationService, ISufiComService
{
    private readonly SmsProviderFactory _providerFactory;
    private readonly VoiceProviderFactory _voiceProviderFactory;
    private readonly TemplateRenderingService _renderingService;
    private readonly ChannelMessageAuditManager _auditManager;
    private readonly IChannelMessageAuditRepository _auditRepository;
    private readonly ILogger<SufiComService> _logger;
    private readonly IStringLocalizer<SufiComResource> _localizer;

    public SufiComService(
        SmsProviderFactory providerFactory,
        VoiceProviderFactory voiceProviderFactory,
        TemplateRenderingService renderingService,
        ChannelMessageAuditManager auditManager,
        IChannelMessageAuditRepository auditRepository,
        ILogger<SufiComService> logger,
        IStringLocalizer<SufiComResource> localizer)
    {
        _providerFactory = providerFactory;
        _voiceProviderFactory = voiceProviderFactory;
        _renderingService = renderingService;
        _auditManager = auditManager;
        _auditRepository = auditRepository;
        _logger = logger;
        _localizer = localizer;
    }

    [RemoteService(false)]
    public virtual async Task<Guid> SendSmsAsync(SmsMessage message)
    {
        await CheckFeatureEnabledAsync(SufiComFeatures.Names.Sms);

        var provider = await _providerFactory.GetConfiguredProviderAsync();
        var content = !string.IsNullOrEmpty(message.TemplateKey)
            ? await _renderingService.RenderAsync(message.TemplateKey, message.TemplateData, message.Culture)
            : message.Content;

        var notificationId = ChannelMessageAuditMetadataHelper.ResolveNotificationId(message.Metadata);
        var audit = await _auditManager.CreateQueuedAsync(
            notificationId,
            NotificationChannels.Sms,
            message.TenantId ?? CurrentTenant.Id,
            recipientAddress: message.Phone,
            source: ChannelMessageAuditMetadataHelper.ResolveSource(message.Metadata),
            category: ChannelMessageAuditMetadataHelper.ResolveCategory(message.Metadata),
            templateKey: message.TemplateKey,
            culture: message.Culture,
            renderedContent: content,
            providerCode: provider.ProviderCode,
            priority: message.Priority,
            repeatCount: null,
            extraProperties: ChannelMessageAuditMetadataHelper.ToExtraProperties(message.Metadata));

        try
        {
            audit = await _auditManager.ApplyStateChangeAsync(audit, x => x.MarkSending());

            var result = await provider.SendAsync(new SmsMessage
            {
                Phone = message.Phone,
                Content = content,
                Priority = message.Priority,
                TenantId = message.TenantId
            });

            if (result.Success)
            {
                audit = await _auditManager.ApplyStateChangeAsync(
                    audit,
                    x => x.MarkSent(result.ExternalId));

                _logger.LogInformation(
                    "SMS sent successfully via {Provider} to {Phone}, AuditId={AuditId}, ExternalId={ExternalId}",
                    provider.ProviderCode,
                    message.Phone,
                    audit.Id,
                    result.ExternalId);
            }
            else
            {
                var reason = OtpFailureMessages.Localize(_localizer, result.ErrorMessage);
                audit = await _auditManager.ApplyStateChangeAsync(
                    audit,
                    x => x.MarkFailed(reason));

                _logger.LogError(
                    "SMS send failed via {Provider} to {Phone}. Reason={Reason}",
                    provider.ProviderCode,
                    message.Phone,
                    reason);
            }

            return audit.Id;
        }
        catch (Exception ex)
        {
            OtpFailureMessages.LogFailure(_logger, provider.ProviderCode, ex);

            await _auditManager.ApplyStateChangeAsync(
                audit,
                x => x.MarkFailed(_localizer["Communication:ProviderRequestFailed"]));

            throw new BusinessException(SufiComDomainErrorCodes.ProviderSendFailed)
                .WithData("ProviderCode", provider.ProviderCode)
                .WithData("Error", _localizer["Communication:ProviderRequestFailed"]);
        }
    }

    [RemoteService(false)]
    public virtual async Task<Guid> SendVoiceCallAsync(VoiceCallMessage message)
    {
        await CheckFeatureEnabledAsync(SufiComFeatures.Names.Voice);

        var content = message.Content;
        if (!string.IsNullOrEmpty(message.TemplateKey))
        {
            content = await _renderingService.RenderAsync(message.TemplateKey, message.TemplateData, message.Culture);
        }

        var provider = await _voiceProviderFactory.GetConfiguredProviderAsync();
        var notificationId = ChannelMessageAuditMetadataHelper.ResolveNotificationId(message.Metadata);
        var audit = await _auditManager.CreateQueuedAsync(
            notificationId,
            NotificationChannels.Voice,
            message.TenantId ?? CurrentTenant.Id,
            recipientAddress: message.Phone,
            source: ChannelMessageAuditMetadataHelper.ResolveSource(message.Metadata),
            category: ChannelMessageAuditMetadataHelper.ResolveCategory(message.Metadata),
            templateKey: message.TemplateKey,
            culture: message.Culture,
            renderedContent: content,
            providerCode: provider.ProviderCode,
            priority: message.Priority,
            repeatCount: message.RepeatCount,
            extraProperties: ChannelMessageAuditMetadataHelper.ToExtraProperties(message.Metadata));

        try
        {
            audit = await _auditManager.ApplyStateChangeAsync(audit, x => x.MarkSending());

            var result = await provider.SendAsync(new VoiceCallMessage
            {
                Phone = message.Phone,
                Content = content,
                Priority = message.Priority,
                RepeatCount = message.RepeatCount,
                TenantId = message.TenantId
            });

            if (result.Success)
            {
                audit = await _auditManager.ApplyStateChangeAsync(
                    audit,
                    x => x.MarkSent(result.ExternalId));

                _logger.LogInformation(
                    "Voice call initiated successfully via {Provider} to {Phone}, AuditId={AuditId}",
                    provider.ProviderCode,
                    message.Phone,
                    audit.Id);
            }
            else
            {
                var reason = OtpFailureMessages.Localize(_localizer, result.ErrorMessage);
                audit = await _auditManager.ApplyStateChangeAsync(
                    audit,
                    x => x.MarkFailed(reason));

                _logger.LogError(
                    "Voice call failed via {Provider} to {Phone}. Reason={Reason}",
                    provider.ProviderCode,
                    message.Phone,
                    reason);
            }

            return audit.Id;
        }
        catch (Exception ex)
        {
            OtpFailureMessages.LogFailure(_logger, provider.ProviderCode, ex);

            await _auditManager.ApplyStateChangeAsync(
                audit,
                x => x.MarkFailed(_localizer["Communication:ProviderRequestFailed"]));

            throw new BusinessException(SufiComDomainErrorCodes.ProviderSendFailed)
                .WithData("ProviderCode", provider.ProviderCode)
                .WithData("Error", _localizer["Communication:ProviderRequestFailed"]);
        }
    }

    /// <summary>
    /// HTTP-facing status lookup. SendSms/SendVoice stay unauthorized so OTP and
    /// in-process notification handlers keep working without a user principal.
    /// </summary>
    [Authorize(SufiComPermissions.Admin.Logs.View)]
    public virtual async Task<MessageDeliveryStatus> GetDeliveryStatusAsync(Guid messageId)
    {
        var audit = await _auditRepository.FindAsync(messageId);
        if (audit == null)
        {
            throw new BusinessException(SufiComDomainErrorCodes.MessageNotFound)
                .WithData("MessageId", messageId);
        }

        return new MessageDeliveryStatus
        {
            MessageId = audit.Id,
            State = MapToDeliveryState(audit.State),
            SentAt = audit.SentAt ?? audit.CreationTime,
            DeliveredAt = audit.DeliveredAt,
            FailureReason = audit.FailureReason,
            ExternalId = audit.ExternalId,
            ProviderCode = audit.ProviderCode ?? string.Empty
        };
    }

    protected virtual async Task CheckFeatureEnabledAsync(string featureName)
    {
        if (!await FeatureChecker.IsEnabledAsync(featureName))
        {
            throw new BusinessException(SufiComDomainErrorCodes.FeatureDisabled)
                .WithData("Feature", featureName);
        }
    }

    private static DeliveryState MapToDeliveryState(ChannelMessageAuditState state) => state switch
    {
        ChannelMessageAuditState.Queued => DeliveryState.Queued,
        ChannelMessageAuditState.Rendering => DeliveryState.Sending,
        ChannelMessageAuditState.Sending => DeliveryState.Sending,
        ChannelMessageAuditState.Sent => DeliveryState.Sent,
        ChannelMessageAuditState.Delivered => DeliveryState.Delivered,
        ChannelMessageAuditState.Failed => DeliveryState.Failed,
        ChannelMessageAuditState.Skipped => DeliveryState.Failed,
        ChannelMessageAuditState.Expired => DeliveryState.Expired,
        _ => DeliveryState.Queued
    };
}
