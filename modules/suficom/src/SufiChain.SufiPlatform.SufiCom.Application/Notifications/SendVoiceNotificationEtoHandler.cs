using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Features;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Handles <see cref="SendVoiceNotificationEto"/> by delegating to <see cref="ISufiComService.SendVoiceCallAsync"/>.
/// </summary>
public class SendVoiceNotificationEtoHandler :
    IDistributedEventHandler<SendVoiceNotificationEto>,
    ITransientDependency
{
    private readonly ISufiComService _sufiComService;
    private readonly ChannelMessageAuditManager _auditManager;
    private readonly IFeatureChecker _featureChecker;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<SendVoiceNotificationEtoHandler> _logger;

    public SendVoiceNotificationEtoHandler(
        ISufiComService sufiComService,
        ChannelMessageAuditManager auditManager,
        IFeatureChecker featureChecker,
        ICurrentTenant currentTenant,
        ILogger<SendVoiceNotificationEtoHandler> logger)
    {
        _sufiComService = sufiComService;
        _auditManager = auditManager;
        _featureChecker = featureChecker;
        _currentTenant = currentTenant;
        _logger = logger;
    }

    [UnitOfWork]
    public virtual async Task HandleEventAsync(SendVoiceNotificationEto eventData)
    {
        using (_currentTenant.Change(eventData.TenantId))
        {
            if (eventData.To is not { Count: > 0 })
            {
                await _auditManager.CreateSkippedAsync(
                    eventData.NotificationId,
                    NotificationChannels.Voice,
                    "No voice recipients supplied.",
                    eventData.TenantId,
                    source: eventData.Source,
                    category: eventData.Category,
                    failureCode: "NoRecipients");
                return;
            }

            if (!await _featureChecker.IsEnabledAsync(SufiComFeatures.Names.Enable) ||
                !await _featureChecker.IsEnabledAsync(SufiComFeatures.Names.Voice))
            {
                foreach (var phone in eventData.To)
                {
                    await _auditManager.CreateSkippedAsync(
                        eventData.NotificationId,
                        NotificationChannels.Voice,
                        "Voice feature is disabled.",
                        eventData.TenantId,
                        recipientAddress: phone,
                        source: eventData.Source,
                        category: eventData.Category,
                        failureCode: "FeatureDisabled");
                }

                _logger.LogDebug(
                    "Skipping voice notification {NotificationId}: voice feature is disabled.",
                    eventData.NotificationId);
                return;
            }

            foreach (var phone in eventData.To)
            {
                try
                {
                    await _sufiComService.SendVoiceCallAsync(new VoiceCallMessage
                    {
                        Phone = phone,
                        Content = eventData.Text,
                        TemplateKey = eventData.TemplateName,
                        TemplateData = eventData.TemplateData,
                        Culture = eventData.Culture,
                        TenantId = eventData.TenantId,
                        Metadata = BuildMetadata(eventData)
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed sending voice notification {NotificationId} to {Phone}.",
                        eventData.NotificationId,
                        phone);
                }
            }
        }
    }

    protected virtual Dictionary<string, object> BuildMetadata(SendVoiceNotificationEto eventData)
    {
        var metadata = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            [ChannelMessageAuditMetadataHelper.NotificationIdKey] = eventData.NotificationId,
            [ChannelMessageAuditMetadataHelper.SourceKey] = eventData.Source
        };

        if (!string.IsNullOrWhiteSpace(eventData.Category))
        {
            metadata[ChannelMessageAuditMetadataHelper.CategoryKey] = eventData.Category;
        }

        return metadata;
    }
}
