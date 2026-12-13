using System;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.Data;
using Volo.Abp.Domain.Services;
using Volo.Abp.EventBus.Local;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Creates and updates channel message audit rows and publishes stats events.
/// </summary>
public class ChannelMessageAuditManager : DomainService
{
    protected IChannelMessageAuditRepository AuditRepository { get; }
    protected ILocalEventBus LocalEventBus { get; }

    public ChannelMessageAuditManager(
        IChannelMessageAuditRepository auditRepository,
        ILocalEventBus localEventBus)
    {
        AuditRepository = auditRepository;
        LocalEventBus = localEventBus;
    }

    public virtual async Task<ChannelMessageAudit> CreateQueuedAsync(
        Guid notificationId,
        NotificationChannels channel,
        Guid? tenantId = null,
        Guid? recipientUserId = null,
        string? recipientAddress = null,
        string? recipientDisplayName = null,
        string? source = null,
        string? category = null,
        string? templateKey = null,
        string? culture = null,
        string? renderedSubject = null,
        string? renderedContent = null,
        string? providerCode = null,
        MessagePriority priority = MessagePriority.Normal,
        int? repeatCount = null,
        ExtraPropertyDictionary? extraProperties = null,
        CancellationToken cancellationToken = default)
    {
        var audit = new ChannelMessageAudit(
            GuidGenerator.Create(),
            notificationId,
            channel,
            ChannelMessageAuditState.Queued,
            tenantId,
            recipientUserId,
            recipientAddress,
            recipientDisplayName,
            source,
            category,
            templateKey,
            culture,
            renderedSubject,
            renderedContent,
            providerCode,
            priority,
            repeatCount,
            extraProperties);

        audit = await AuditRepository.InsertAsync(audit, autoSave: true, cancellationToken: cancellationToken);
        await PublishChangedAsync(audit, null, cancellationToken);
        return audit;
    }

    public virtual async Task<ChannelMessageAudit> CreateDeliveredAsync(
        Guid notificationId,
        NotificationChannels channel,
        Guid? tenantId = null,
        Guid? recipientUserId = null,
        string? recipientAddress = null,
        string? recipientDisplayName = null,
        string? source = null,
        string? category = null,
        string? renderedSubject = null,
        string? renderedContent = null,
        ExtraPropertyDictionary? extraProperties = null,
        CancellationToken cancellationToken = default)
    {
        var audit = new ChannelMessageAudit(
            GuidGenerator.Create(),
            notificationId,
            channel,
            ChannelMessageAuditState.Delivered,
            tenantId,
            recipientUserId,
            recipientAddress,
            recipientDisplayName,
            source,
            category,
            renderedSubject: renderedSubject,
            renderedContent: renderedContent,
            extraProperties: extraProperties);

        audit = await AuditRepository.InsertAsync(audit, autoSave: true, cancellationToken: cancellationToken);
        await PublishChangedAsync(audit, null, cancellationToken);
        return audit;
    }

    public virtual async Task<ChannelMessageAudit> CreateSkippedAsync(
        Guid notificationId,
        NotificationChannels channel,
        string reason,
        Guid? tenantId = null,
        string? recipientAddress = null,
        string? source = null,
        string? category = null,
        string? failureCode = null,
        CancellationToken cancellationToken = default)
    {
        var audit = new ChannelMessageAudit(
            GuidGenerator.Create(),
            notificationId,
            channel,
            ChannelMessageAuditState.Queued,
            tenantId,
            recipientAddress: recipientAddress,
            source: source,
            category: category);

        audit.MarkSkipped(reason, failureCode);
        audit = await AuditRepository.InsertAsync(audit, autoSave: true, cancellationToken: cancellationToken);
        await PublishChangedAsync(audit, ChannelMessageAuditState.Queued, cancellationToken);
        return audit;
    }

    public virtual async Task<ChannelMessageAudit> ApplyStateChangeAsync(
        ChannelMessageAudit audit,
        Action<ChannelMessageAudit> change,
        CancellationToken cancellationToken = default)
    {
        var previousState = audit.State;
        change(audit);
        audit = await AuditRepository.UpdateAsync(audit, autoSave: true, cancellationToken: cancellationToken);

        if (previousState != audit.State)
        {
            await PublishChangedAsync(audit, previousState, cancellationToken);
        }

        return audit;
    }

    public virtual async Task InsertManyDeliveredAsync(
        System.Collections.Generic.IReadOnlyList<ChannelMessageAudit> audits,
        CancellationToken cancellationToken = default)
    {
        if (audits.Count == 0)
        {
            return;
        }

        await AuditRepository.InsertManyAsync(audits, autoSave: true, cancellationToken: cancellationToken);

        foreach (var audit in audits)
        {
            await PublishChangedAsync(audit, null, cancellationToken);
        }
    }

    protected virtual Task PublishChangedAsync(
        ChannelMessageAudit audit,
        ChannelMessageAuditState? previousState,
        CancellationToken cancellationToken)
    {
        return LocalEventBus.PublishAsync(new ChannelMessageAuditChangedEto
        {
            Id = GuidGenerator.Create(),
            TenantId = audit.TenantId,
            OccurredAt = Clock.Now,
            AuditId = audit.Id,
            NotificationId = audit.NotificationId,
            Channel = audit.Channel,
            PreviousState = previousState,
            NewState = audit.State,
            StatDate = audit.CreationTime.Date
        });
    }
}
