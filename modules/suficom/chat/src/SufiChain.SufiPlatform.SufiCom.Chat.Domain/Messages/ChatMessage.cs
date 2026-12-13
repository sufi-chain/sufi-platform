using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public class ChatMessage : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid SessionId { get; protected set; }

    public virtual string Body { get; protected set; } = string.Empty;

    public virtual ChatMessageSenderKind SenderKind { get; protected set; }

    public virtual Guid? SenderUserId { get; protected set; }

    public virtual string? AnonymousVisitorId { get; protected set; }

    public virtual bool IsInternal { get; protected set; }

    /// <summary>
    /// Identifies one assistant turn. A retry of that turn uses the same id.
    /// Empty for visitor, operator, and system messages.
    /// </summary>
    public virtual Guid? AssistantOperationId { get; protected set; }

    public virtual int AssistantPartIndex { get; protected set; }

    public virtual List<Guid> AttachmentFileIds { get; protected set; } = new();

    protected ChatMessage()
    {
    }

    public ChatMessage(
        Guid id,
        Guid? tenantId,
        Guid sessionId,
        string body,
        ChatMessageSenderKind senderKind,
        Guid? senderUserId = null,
        string? anonymousVisitorId = null,
        bool isInternal = false,
        ChatMessageMetadataModel? metadata = null,
        IEnumerable<Guid>? attachmentFileIds = null,
        bool preserveBodyEdges = false)
        : base(id)
    {
        TenantId = tenantId;
        SessionId = sessionId;
        SenderKind = senderKind;
        SenderUserId = senderUserId;
        AnonymousVisitorId = anonymousVisitorId.IsNullOrWhiteSpace()
            ? null
            : Check.Length(anonymousVisitorId, nameof(anonymousVisitorId), ChatConsts.MaxAnonymousVisitorIdLength);
        IsInternal = isInternal;
        SetBody(body, preserveBodyEdges);
        SetMetadata(metadata);

        if (attachmentFileIds != null)
        {
            AttachmentFileIds.AddRange(attachmentFileIds);
        }
    }

    /// <summary>
    /// Sets the body. A normal send trims. Split assistant parts pass <paramref name="preserveBodyEdges"/>
    /// so a separator at a part boundary is stored.
    /// </summary>
    public virtual void SetBody(string body, bool preserveBodyEdges = false)
    {
        body ??= string.Empty;

        if (!preserveBodyEdges)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                Body = string.Empty;
                return;
            }

            Body = Check.Length(body.Trim(), nameof(body), ChatConsts.MaxMessageBodyLength);
            return;
        }

        Body = Check.Length(body, nameof(body), ChatConsts.MaxMessageBodyLength);
    }

    public virtual void AssignAssistantOperation(Guid operationId, int partIndex)
    {
        if (operationId == Guid.Empty)
        {
            throw new AbpException("An assistant transcript operation id is required.");
        }

        AssistantOperationId = operationId;
        AssistantPartIndex = partIndex;
    }

    public virtual bool IsAssistantEffectDone(string effect)
    {
        return string.Equals(GetExtraPropertyString(AssistantEffectKey(effect)), "1", StringComparison.Ordinal);
    }

    public virtual void MarkAssistantEffectDone(string effect)
    {
        ExtraProperties[AssistantEffectKey(effect)] = "1";
    }

    public static string AssistantEffectKey(string effect)
    {
        return "chat.assistantEffect." + effect;
    }

    public virtual void MarkAsQuestionCard()
    {
        SetMetadata(ChatMessageMetadata.CreateQuestionCard());
    }

    public virtual void SetMetadata(ChatMessageMetadataModel? metadata)
    {
        SetOptionalExtraProperty(
            ChatMessageExtraPropertyKeys.ContentKind,
            metadata?.ContentKind.ToString());
        SetOptionalExtraProperty(ChatMessageExtraPropertyKeys.Location, metadata?.Location);
        SetOptionalExtraProperty(ChatMessageExtraPropertyKeys.Voice, metadata?.Voice);
        SetOptionalExtraProperty(ChatMessageExtraPropertyKeys.QuestionCard, metadata?.QuestionCard);
    }

    public virtual ChatMessageMetadataModel? GetMetadata()
    {
        return ChatMessageMetadata.FromExtraProperties(ExtraProperties);
    }

    public virtual void SetConnectorMetadata(ChannelMessageConnectorMetadata? metadata)
    {
        SetOptionalExtraProperty(
            ChatMessageExtraPropertyKeys.ConnectorProvider,
            NormalizeConnectorValue(metadata?.ConnectorName, nameof(ChannelMessageConnectorMetadata.ConnectorName), ChannelConsts.MaxConnectorNameLength));
        SetOptionalExtraProperty(
            ChatMessageExtraPropertyKeys.ConnectorMessageRef,
            NormalizeConnectorValue(metadata?.ExternalMessageId, nameof(ChannelMessageConnectorMetadata.ExternalMessageId), ChannelConsts.MaxExternalIdLength));
        SetOptionalExtraProperty(
            ChatMessageExtraPropertyKeys.ConnectorReplyToMessageRef,
            NormalizeConnectorValue(metadata?.InReplyToExternalMessageId, nameof(ChannelMessageConnectorMetadata.InReplyToExternalMessageId), ChannelConsts.MaxExternalIdLength));
        SetOptionalExtraProperty(
            ChatMessageExtraPropertyKeys.ConnectorConnectionId,
            metadata is { ConnectionId: { } connectionId } && connectionId != Guid.Empty
                ? connectionId.ToString("D")
                : null);
    }

    public virtual ChannelMessageConnectorMetadata? GetConnectorMetadata()
    {
        var connectorName = GetExtraPropertyString(ChatMessageExtraPropertyKeys.ConnectorProvider);
        var externalMessageId = GetExtraPropertyString(ChatMessageExtraPropertyKeys.ConnectorMessageRef);
        if (connectorName.IsNullOrWhiteSpace() || externalMessageId.IsNullOrWhiteSpace())
        {
            return null;
        }

        return new ChannelMessageConnectorMetadata
        {
            ConnectorName = connectorName,
            ExternalMessageId = externalMessageId,
            InReplyToExternalMessageId = GetExtraPropertyString(ChatMessageExtraPropertyKeys.ConnectorReplyToMessageRef),
            ConnectionId = TryGetExtraPropertyGuid(ChatMessageExtraPropertyKeys.ConnectorConnectionId)
        };
    }

    protected virtual void SetOptionalExtraProperty(string key, object? value)
    {
        if (value == null)
        {
            ExtraProperties.Remove(key);
            return;
        }

        ExtraProperties[key] = value;
    }

    protected virtual string? GetExtraPropertyString(string key)
    {
        return ExtraProperties.TryGetValue(key, out var value)
            ? value?.ToString()
            : null;
    }

    protected virtual Guid? TryGetExtraPropertyGuid(string key)
    {
        return Guid.TryParse(GetExtraPropertyString(key), out var value) && value != Guid.Empty
            ? value
            : null;
    }

    protected virtual string? NormalizeConnectorValue(string? value, string parameterName, int maxLength)
    {
        return value.IsNullOrWhiteSpace()
            ? null
            : Check.Length(value.Trim(), parameterName, maxLength);
    }
}
