using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Data;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

public class SendChatMessageInput
{
    public ExtraPropertyDictionary ExtraProperties { get; set; } = new();

    [Required]
    public Guid SessionId { get; set; }

    [StringLength(ChatConsts.MaxMessageBodyLength)]
    public string Body { get; set; } = string.Empty;

    public ChatMessageSenderKind SenderKind { get; set; } = ChatMessageSenderKind.Visitor;

    public Guid? SenderUserId { get; set; }

    [StringLength(ChatConsts.MaxAnonymousVisitorIdLength)]
    public string? AnonymousVisitorId { get; set; }

    public string? AnonymousClientIpHash { get; set; }

    public AccessMode AccessMode { get; set; } = AccessMode.PublicAuthenticated;

    public bool IsInternal { get; set; }

    public ChatMessageMetadataModel? Metadata { get; set; }

    public List<Guid> AttachmentFileIds { get; set; } = new();

    public Guid? ModelConfigurationId { get; set; }

    public string? ReasoningEffort { get; set; }

    /// <summary>
    /// One id for one operator send. A retry after a dropped hub echo sends the same id and is not stored twice.
    /// </summary>
    public Guid? ClientMessageId { get; set; }
}

/// <summary>
/// Full assistant text. Longer than the body column is stored as ordered parts in one transaction.
/// </summary>
public class SendAssistantTranscriptInput
{
    public ExtraPropertyDictionary ExtraProperties { get; set; } = new();

    [Required]
    public Guid SessionId { get; set; }

    [Required]
    public string Body { get; set; } = string.Empty;

    public AccessMode AccessMode { get; set; } = AccessMode.PublicAuthenticated;

    public bool IsInternal { get; set; }

    public Guid? ModelConfigurationId { get; set; }

    public string? ReasoningEffort { get; set; }

    /// <summary>
    /// Identity of this assistant turn. A retry sends the same id. Another turn sends a new id,
    /// even when the text matches.
    /// </summary>
    public Guid OperationId { get; set; }
}

/// <summary>
/// Operation id for one user turn in one session. A new turn always receives a new id.
/// Retrying a failed save is <see cref="RetryFailedTurn"/>, and only for that same session and turn.
/// </summary>
public sealed class AssistantTranscriptAttempt
{
    private Guid _operationId;
    private Guid _sessionId;
    private Guid _turnId;
    private bool _failed;

    public Guid BeginTurn(Guid sessionId, Guid turnId)
    {
        if (sessionId == Guid.Empty || turnId == Guid.Empty)
        {
            throw new ArgumentException("A turn needs a session and a user message.");
        }

        _operationId = Guid.NewGuid();
        _sessionId = sessionId;
        _turnId = turnId;
        _failed = false;
        return _operationId;
    }

    public void NoteFailure()
    {
        if (_operationId == Guid.Empty)
        {
            throw new InvalidOperationException("No assistant turn is open.");
        }

        _failed = true;
    }

    public Guid RetryFailedTurn(Guid sessionId, Guid turnId)
    {
        if (!_failed || _operationId == Guid.Empty || _sessionId != sessionId || _turnId != turnId)
        {
            throw new InvalidOperationException("This failed turn cannot be retried.");
        }

        return _operationId;
    }

    public void LeaveSession(Guid sessionId)
    {
        if (_sessionId != sessionId)
        {
            Clear();
        }
    }

    public void Complete()
    {
        Clear();
    }

    private void Clear()
    {
        _operationId = Guid.Empty;
        _sessionId = Guid.Empty;
        _turnId = Guid.Empty;
        _failed = false;
    }
}

public class GetChatMessageListInput : PagedAndSortedResultRequestDto
{
    [Required]
    public Guid SessionId { get; set; }

    public bool IncludeInternal { get; set; }
}
