using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Chat.Events;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

public class ChatSession : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual string? Title { get; protected set; }

    public virtual AccessMode AccessMode { get; protected set; }

    public virtual ConversationKind ConversationKind { get; protected set; }

    public virtual ChannelOrigin ChannelOrigin { get; protected set; }

    /// <summary>
    /// Business channel this conversation belongs to. Null until a channel creates the session.
    /// No foreign key: SufiCom owns the channel row. Later connectors, including Telegram, call <see cref="AssignChannel"/>.
    /// </summary>
    public virtual Guid? ChannelId { get; protected set; }

    /// <summary>
    /// Operator queue copied from the channel at handoff. Null until a channel queue is assigned.
    /// </summary>
    public virtual Guid? QueueId { get; protected set; }

    /// <summary>
    /// CRM contact linked from the Telegram or email sender. Null until a contact is matched.
    /// No foreign key: CRM owns the contact row.
    /// </summary>
    public virtual Guid? ContactId { get; protected set; }

    public virtual ChatSessionStatus Status { get; protected set; }

    public virtual DateTime? LastMessageTime { get; protected set; }

    /// <summary>
    /// SufiForms submission this conversation links back to.
    /// Null when the conversation has no form submission. No foreign key: Forms owns that row.
    /// </summary>
    public virtual Guid? FormRecordId { get; protected set; }

    protected ChatSession()
    {
    }

    public ChatSession(
        Guid id,
        Guid? tenantId,
        string? title,
        AccessMode accessMode,
        ConversationKind conversationKind,
        ChannelOrigin channelOrigin,
        ChannelSessionConnectorMetadata? connectorMetadata = null)
        : base(id)
    {
        TenantId = tenantId;
        AccessMode = accessMode;
        ConversationKind = conversationKind;
        ChannelOrigin = channelOrigin;
        Status = ChatSessionStatus.Open;
        SetTitle(title);
        SetConnectorMetadata(connectorMetadata);

        AddLocalEvent(new ChatSessionCreatedEvent(Id, TenantId));
    }

    public virtual void AssignChannel(Guid channelId)
    {
        if (channelId == Guid.Empty)
        {
            throw new BusinessException(ChatErrorCodes.ChannelNotFound);
        }

        ChannelId = channelId;
    }

    public virtual void AssignQueue(Guid queueId)
    {
        if (queueId == Guid.Empty)
        {
            throw new BusinessException(ChatErrorCodes.QueueNotFound);
        }

        QueueId = queueId;
    }

    public virtual void AssignContact(Guid contactId)
    {
        if (contactId == Guid.Empty)
        {
            throw new BusinessException(ChatErrorCodes.ContactNotFound);
        }

        ContactId = contactId;
    }

    public virtual void SetFormRecordId(Guid? formRecordId)
    {
        FormRecordId = formRecordId is null || formRecordId == Guid.Empty
            ? null
            : formRecordId;
    }

    public virtual void SetTitle(string? title)
    {
        Title = title.IsNullOrWhiteSpace()
            ? null
            : Check.Length(title, nameof(title), ChatConsts.MaxTitleLength);
    }

    public virtual void SetConnectorMetadata(ChannelSessionConnectorMetadata? metadata)
    {
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.ConnectorProvider,
            NormalizeConnectorValue(metadata?.ConnectorName, nameof(ChannelSessionConnectorMetadata.ConnectorName), ChannelConsts.MaxConnectorNameLength));
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.ConnectorThreadRef,
            NormalizeConnectorValue(metadata?.ExternalThreadId, nameof(ChannelSessionConnectorMetadata.ExternalThreadId), ChannelConsts.MaxExternalIdLength));
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.ConnectorLastMessageRef,
            NormalizeConnectorValue(metadata?.LastExternalMessageId, nameof(ChannelSessionConnectorMetadata.LastExternalMessageId), ChannelConsts.MaxExternalIdLength));
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.ConnectorReplyToMessageRef,
            NormalizeConnectorValue(metadata?.InReplyToExternalMessageId, nameof(ChannelSessionConnectorMetadata.InReplyToExternalMessageId), ChannelConsts.MaxExternalIdLength));
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.ConnectorParticipantAddress,
            NormalizeConnectorValue(metadata?.ExternalParticipantAddress, nameof(ChannelSessionConnectorMetadata.ExternalParticipantAddress), ChannelConsts.MaxExternalIdLength));
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.ConnectorParticipantName,
            NormalizeConnectorValue(metadata?.ExternalParticipantName, nameof(ChannelSessionConnectorMetadata.ExternalParticipantName), ChannelConsts.MaxDisplayNameLength));
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.ConnectorConnectionId,
            metadata is { ConnectionId: { } connectionId } && connectionId != Guid.Empty
                ? connectionId.ToString("D")
                : null);
    }

    public virtual ChannelSessionConnectorMetadata? GetConnectorMetadata()
    {
        var connectorName = GetExtraPropertyString(ChatSessionExtraPropertyKeys.ConnectorProvider);
        var externalThreadId = GetExtraPropertyString(ChatSessionExtraPropertyKeys.ConnectorThreadRef);
        if (connectorName.IsNullOrWhiteSpace() || externalThreadId.IsNullOrWhiteSpace())
        {
            return null;
        }

        return new ChannelSessionConnectorMetadata
        {
            ConnectorName = connectorName,
            ExternalThreadId = externalThreadId,
            LastExternalMessageId = GetExtraPropertyString(ChatSessionExtraPropertyKeys.ConnectorLastMessageRef),
            InReplyToExternalMessageId = GetExtraPropertyString(ChatSessionExtraPropertyKeys.ConnectorReplyToMessageRef),
            ExternalParticipantAddress = GetExtraPropertyString(ChatSessionExtraPropertyKeys.ConnectorParticipantAddress),
            ExternalParticipantName = GetExtraPropertyString(ChatSessionExtraPropertyKeys.ConnectorParticipantName),
            ConnectionId = TryGetExtraPropertyGuid(ChatSessionExtraPropertyKeys.ConnectorConnectionId)
        };
    }

    public virtual bool MatchesEmailReference(string connectorName, IReadOnlyCollection<string> lookupIds)
    {
        var metadata = GetConnectorMetadata();
        if (metadata == null ||
            !string.Equals(metadata.ConnectorName, connectorName, StringComparison.OrdinalIgnoreCase) ||
            lookupIds == null ||
            lookupIds.Count == 0)
        {
            return false;
        }

        foreach (var id in lookupIds)
        {
            if (id.IsNullOrWhiteSpace())
            {
                continue;
            }

            if (string.Equals(id, metadata.ExternalThreadId, StringComparison.Ordinal) ||
                string.Equals(id, metadata.LastExternalMessageId, StringComparison.Ordinal) ||
                string.Equals(id, metadata.InReplyToExternalMessageId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public virtual void SetAssistantContext(
        Guid? workspaceId,
        string? workspaceName,
        Guid? assistantId,
        bool externalOrchestration = false,
        ChatSessionOrigin origin = ChatSessionOrigin.Default)
    {
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.AssistantWorkspaceId,
            workspaceId.HasValue && workspaceId.Value != Guid.Empty
                ? workspaceId.Value.ToString("D")
                : null);
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.AssistantWorkspaceName,
            workspaceName.IsNullOrWhiteSpace() ? null : workspaceName!.Trim());
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.AssistantId,
            assistantId.HasValue && assistantId.Value != Guid.Empty
                ? assistantId.Value.ToString("D")
                : null);
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.OrchestrationMode,
            externalOrchestration
                ? ChatAssistantMetadata.ExternalOrchestrationMode
                : ChatAssistantMetadata.InternalOrchestrationMode);
        SetOptionalExtraProperty(
            ChatSessionExtraPropertyKeys.SessionOrigin,
            origin.ToString());
    }

    /// <summary>
    /// Records the authenticated creator even when <see cref="ICurrentUser"/> has no tenant claim.
    /// ABP's audit setter skips CreatorId when the user tenant and the entity tenant differ,
    /// which left tenant sessions with CreatorId null while host sessions were stamped.
    /// </summary>
    public virtual void AssignCreator(Guid creatorId)
    {
        if (creatorId == Guid.Empty)
        {
            return;
        }

        CreatorId = creatorId;
    }

    public virtual Guid? GetAssistantWorkspaceId()
    {
        return TryGetExtraPropertyGuid(ChatSessionExtraPropertyKeys.AssistantWorkspaceId);
    }

    public virtual string? GetAssistantWorkspaceName()
    {
        return GetExtraPropertyString(ChatSessionExtraPropertyKeys.AssistantWorkspaceName);
    }

    public virtual Guid? GetAssistantId()
    {
        return TryGetExtraPropertyGuid(ChatSessionExtraPropertyKeys.AssistantId);
    }

    public virtual bool IsExternallyOrchestrated()
    {
        return string.Equals(
            GetExtraPropertyString(ChatSessionExtraPropertyKeys.OrchestrationMode),
            ChatAssistantMetadata.ExternalOrchestrationMode,
            StringComparison.OrdinalIgnoreCase);
    }

    public virtual ChatSessionOrigin GetOrigin()
    {
        return Enum.TryParse<ChatSessionOrigin>(
            GetExtraPropertyString(ChatSessionExtraPropertyKeys.SessionOrigin),
            ignoreCase: true,
            out var origin)
            ? origin
            : ChatSessionOrigin.Default;
    }

    public virtual void MarkMessageReceived(Guid messageId, DateTime messageTime)
    {
        LastMessageTime = messageTime;
        AddLocalEvent(new ChatMessageSentEvent(messageId, Id, TenantId));
    }

    public virtual void EnsureOpen()
    {
        if (Status == ChatSessionStatus.Closed)
        {
            throw new BusinessException(ChatErrorCodes.SessionClosed)
                .WithData(nameof(Id), Id);
        }
    }

    public virtual void Close(Guid? closedByUserId = null)
    {
        if (Status == ChatSessionStatus.Closed)
        {
            return;
        }

        Status = ChatSessionStatus.Closed;
        AddLocalEvent(new ChatSessionClosedEvent(Id, TenantId, closedByUserId));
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
