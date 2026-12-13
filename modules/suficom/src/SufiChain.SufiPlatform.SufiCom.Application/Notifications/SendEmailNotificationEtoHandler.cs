using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Email;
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
/// Handles <see cref="SendEmailNotificationEto"/> with unified channel message auditing.
/// </summary>
public class SendEmailNotificationEtoHandler :
    IDistributedEventHandler<SendEmailNotificationEto>,
    ITransientDependency
{
    private readonly IEmailSender _emailSender;
    private readonly TemplateRenderingService _templateRenderingService;
    private readonly ChannelMessageAuditManager _auditManager;
    private readonly IFeatureChecker _featureChecker;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<SendEmailNotificationEtoHandler> _logger;

    public SendEmailNotificationEtoHandler(
        IEmailSender emailSender,
        TemplateRenderingService templateRenderingService,
        ChannelMessageAuditManager auditManager,
        IFeatureChecker featureChecker,
        ICurrentTenant currentTenant,
        ILogger<SendEmailNotificationEtoHandler> logger)
    {
        _emailSender = emailSender;
        _templateRenderingService = templateRenderingService;
        _auditManager = auditManager;
        _featureChecker = featureChecker;
        _currentTenant = currentTenant;
        _logger = logger;
    }

    [UnitOfWork]
    public virtual async Task HandleEventAsync(SendEmailNotificationEto eventData)
    {
        using (_currentTenant.Change(eventData.TenantId))
        {
            if (eventData.To is not { Count: > 0 })
            {
                await _auditManager.CreateSkippedAsync(
                    eventData.NotificationId,
                    NotificationChannels.Email,
                    "No email recipients supplied.",
                    eventData.TenantId,
                    source: eventData.Source,
                    category: eventData.Category,
                    failureCode: "NoRecipients");
                return;
            }

            if (!await _featureChecker.IsEnabledAsync(SufiComFeatures.Names.Enable) ||
                !await _featureChecker.IsEnabledAsync(SufiComFeatures.Names.EmailEnable))
            {
                foreach (var to in eventData.To)
                {
                    await _auditManager.CreateSkippedAsync(
                        eventData.NotificationId,
                        NotificationChannels.Email,
                        "Email feature is disabled.",
                        eventData.TenantId,
                        recipientAddress: to,
                        source: eventData.Source,
                        category: eventData.Category,
                        failureCode: "FeatureDisabled");
                }

                _logger.LogDebug(
                    "Skipping email notification {NotificationId}: email delivery feature is disabled.",
                    eventData.NotificationId);
                return;
            }

            var (subject, body) = await RenderAsync(eventData);

            foreach (var to in eventData.To)
            {
                var audit = await _auditManager.CreateQueuedAsync(
                    eventData.NotificationId,
                    NotificationChannels.Email,
                    eventData.TenantId,
                    recipientAddress: to,
                    source: eventData.Source,
                    category: eventData.Category,
                    templateKey: eventData.TemplateName,
                    culture: eventData.Culture,
                    renderedSubject: subject,
                    renderedContent: body,
                    providerCode: "Email");

                try
                {
                    audit = await _auditManager.ApplyStateChangeAsync(audit, x => x.MarkRendering());
                    audit = await _auditManager.ApplyStateChangeAsync(audit, x => x.MarkSending());

                    await _emailSender.SendAsync(
                        to,
                        subject,
                        body,
                        eventData.IsBodyHtml,
                        cc: eventData.Cc,
                        additionalArgs: string.IsNullOrWhiteSpace(eventData.FromDisplayName)
                            ? null
                            : new AdditionalMessageSendingArgs
                            {
                                FromDisplayName = eventData.FromDisplayName
                            });

                    audit = await _auditManager.ApplyStateChangeAsync(audit, x => x.MarkSent());

                    _logger.LogInformation(
                        "Email notification {NotificationId} sent to {To} via Communication ETO path.",
                        eventData.NotificationId,
                        to);
                }
                catch (Exception ex)
                {
                    await _auditManager.ApplyStateChangeAsync(
                        audit,
                        x => x.MarkFailed("The provider request failed.", "ProviderRequestFailed"));

                    _logger.LogError(
                        ex,
                        "Failed sending email notification {NotificationId} to {To}.",
                        eventData.NotificationId,
                        to);
                }
            }
        }
    }

    protected virtual async Task<(string Subject, string Body)> RenderAsync(SendEmailNotificationEto eventData)
    {
        if (!string.IsNullOrWhiteSpace(eventData.TemplateName))
        {
            var body = await _templateRenderingService.RenderAsync(
                eventData.TemplateName!,
                eventData.TemplateData,
                eventData.Culture);

            var subject = !string.IsNullOrWhiteSpace(eventData.Subject)
                ? eventData.Subject
                : eventData.TemplateName!;

            return (subject!, body);
        }

        return (eventData.Subject, eventData.Body);
    }
}
