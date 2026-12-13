using System;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

using Volo.Abp.ObjectExtending;
namespace SufiChain.SufiPlatform.SufiCom.Communication.Entities;

/// <summary>
/// Unified outbound channel message audit row for SMS, voice, email, and in-app delivery.
/// </summary>
public class ChannelMessageAudit : CreationAuditedAggregateRoot<Guid>, IMultiTenant, IHasExtraProperties
{
    public new ExtraPropertyDictionary ExtraProperties { get; protected set; } = new();

    public Guid? TenantId { get; protected set; }

    public Guid NotificationId { get; protected set; }

    public NotificationChannels Channel { get; protected set; }

    public string? Source { get; protected set; }

    public string? Category { get; protected set; }

    public Guid? RecipientUserId { get; protected set; }

    public string? RecipientAddress { get; protected set; }

    public string? RecipientDisplayName { get; protected set; }

    public string? TemplateKey { get; protected set; }

    public string? Culture { get; protected set; }

    public string? RenderedSubject { get; protected set; }

    public string? RenderedContent { get; protected set; }

    public string? ProviderCode { get; protected set; }

    public string? ExternalId { get; protected set; }

    public ChannelMessageAuditState State { get; protected set; }

    public MessagePriority Priority { get; protected set; }

    public DateTime? SentAt { get; protected set; }

    public DateTime? DeliveredAt { get; protected set; }

    public DateTime? FailedAt { get; protected set; }

    public int? RepeatCount { get; protected set; }

    public int? DurationSeconds { get; protected set; }

    public string? FailureReason { get; protected set; }

    public string? FailureCode { get; protected set; }

    public string? ExceptionType { get; protected set; }

    protected ChannelMessageAudit()
    {
    }

    public ChannelMessageAudit(
        Guid id,
        Guid notificationId,
        NotificationChannels channel,
        ChannelMessageAuditState state,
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
        ExtraPropertyDictionary? extraProperties = null)
        : base(id)
    {
        NotificationId = notificationId;
        Channel = channel;
        State = state;
        TenantId = tenantId;
        RecipientUserId = recipientUserId;
        RecipientAddress = Truncate(recipientAddress, ChannelMessageAuditConsts.MaxRecipientAddressLength);
        RecipientDisplayName = Truncate(recipientDisplayName, ChannelMessageAuditConsts.MaxRecipientDisplayNameLength);
        Source = Truncate(source, ChannelMessageAuditConsts.MaxSourceLength);
        Category = Truncate(category, ChannelMessageAuditConsts.MaxCategoryLength);
        TemplateKey = Truncate(templateKey, ChannelMessageAuditConsts.MaxTemplateKeyLength);
        Culture = Truncate(culture, ChannelMessageAuditConsts.MaxCultureLength);
        RenderedSubject = Truncate(renderedSubject, ChannelMessageAuditConsts.MaxRenderedSubjectLength);
        RenderedContent = Truncate(renderedContent, ChannelMessageAuditConsts.MaxRenderedContentLength);
        ProviderCode = Truncate(providerCode, ChannelMessageAuditConsts.MaxProviderCodeLength);
        Priority = priority;
        RepeatCount = repeatCount;

        if (extraProperties != null)
        {
            foreach (var extraProperty in extraProperties)
            {
                ExtraProperties[extraProperty.Key] = extraProperty.Value;
            }
        }

        if (state == ChannelMessageAuditState.Delivered)
        {
            DeliveredAt = DateTime.UtcNow;
        }
    }

    public virtual void MarkRendering()
    {
        EnsureCanTransition(ChannelMessageAuditState.Rendering);
        State = ChannelMessageAuditState.Rendering;
    }

    public virtual void MarkSending()
    {
        EnsureCanTransition(ChannelMessageAuditState.Sending);
        State = ChannelMessageAuditState.Sending;
    }

    public virtual void MarkSent(string? externalId = null)
    {
        EnsureCanTransition(ChannelMessageAuditState.Sent);
        State = ChannelMessageAuditState.Sent;
        ExternalId = Truncate(externalId, ChannelMessageAuditConsts.MaxExternalIdLength);
        SentAt = DateTime.UtcNow;
    }

    public virtual void MarkDelivered(int? durationSeconds = null)
    {
        EnsureCanTransition(ChannelMessageAuditState.Delivered);
        State = ChannelMessageAuditState.Delivered;
        DeliveredAt = DateTime.UtcNow;
        DurationSeconds = durationSeconds;
    }

    public virtual void MarkFailed(string failureReason, string? failureCode = null, string? exceptionType = null)
    {
        EnsureCanTransition(ChannelMessageAuditState.Failed);
        State = ChannelMessageAuditState.Failed;
        FailureReason = Truncate(failureReason, ChannelMessageAuditConsts.MaxFailureReasonLength);
        FailureCode = Truncate(failureCode, ChannelMessageAuditConsts.MaxFailureCodeLength);
        ExceptionType = Truncate(exceptionType, ChannelMessageAuditConsts.MaxExceptionTypeLength);
        FailedAt = DateTime.UtcNow;
    }

    public virtual void MarkSkipped(string reason, string? failureCode = null)
    {
        if (State is ChannelMessageAuditState.Skipped or ChannelMessageAuditState.Delivered or ChannelMessageAuditState.Failed or ChannelMessageAuditState.Expired)
        {
            throw new BusinessException(SufiComDomainErrorCodes.InvalidAuditStateTransition)
                .WithData("CurrentState", State)
                .WithData("TargetState", ChannelMessageAuditState.Skipped);
        }

        State = ChannelMessageAuditState.Skipped;
        FailureReason = Truncate(reason, ChannelMessageAuditConsts.MaxFailureReasonLength);
        FailureCode = Truncate(failureCode, ChannelMessageAuditConsts.MaxFailureCodeLength);
        FailedAt = DateTime.UtcNow;
    }

    public virtual void MarkExpired()
    {
        EnsureCanTransition(ChannelMessageAuditState.Expired);
        State = ChannelMessageAuditState.Expired;
        FailedAt = DateTime.UtcNow;
    }

    public virtual void SetProviderCode(string providerCode)
    {
        ProviderCode = Truncate(providerCode, ChannelMessageAuditConsts.MaxProviderCodeLength);
    }

    public virtual void SetRenderedContent(string? subject, string? content)
    {
        RenderedSubject = Truncate(subject, ChannelMessageAuditConsts.MaxRenderedSubjectLength);
        RenderedContent = Truncate(content, ChannelMessageAuditConsts.MaxRenderedContentLength);
    }

    private void EnsureCanTransition(ChannelMessageAuditState targetState)
    {
        if (State is ChannelMessageAuditState.Delivered or ChannelMessageAuditState.Failed or ChannelMessageAuditState.Skipped or ChannelMessageAuditState.Expired)
        {
            throw new BusinessException(SufiComDomainErrorCodes.InvalidAuditStateTransition)
                .WithData("CurrentState", State)
                .WithData("TargetState", targetState);
        }
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
