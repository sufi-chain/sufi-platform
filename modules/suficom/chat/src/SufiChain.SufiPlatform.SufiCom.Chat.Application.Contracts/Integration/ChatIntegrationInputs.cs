using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Volo.Abp.Data;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Integration;

public class CreateOwnedPlaygroundSessionInput
{
    [StringLength(ChatConsts.MaxTitleLength)]
    public string? Title { get; set; }

    [Required]
    public Guid AssistantId { get; set; }
}

/// <summary>Input for posting an assistant/bot message via <see cref="IChatIntegrationService"/>.</summary>
public class PostBotMessageInput
{
    public ExtraPropertyDictionary ExtraProperties { get; set; } = new();

    [Required]
    public Guid SessionId { get; set; }

    /// <summary>
    /// Full assistant text. Longer than <see cref="ChatConsts.MaxMessageBodyLength"/> is stored as ordered parts.
    /// </summary>
    [Required]
    public string Body { get; set; } = string.Empty;

    public AccessMode AccessMode { get; set; } = AccessMode.Internal;

    public bool IsInternal { get; set; }

    public Guid? ModelConfigurationId { get; set; }

    public string? ReasoningEffort { get; set; }

    /// <summary>
    /// Identity of this assistant turn. A retry sends the same id.
    /// </summary>
    public Guid OperationId { get; set; }

    /// <summary>
    /// Caller turn id, used when <see cref="OperationId"/> is empty.
    /// A retry of that turn sends the same value.
    /// </summary>
    public Guid? TurnId { get; set; }
}

/// <summary>
/// Picks the operation id a bot retry can send again.
/// A requested id wins. Otherwise the caller turn id is used. Otherwise this call is a new turn.
/// </summary>
public static class AssistantTranscriptOperation
{
    public static Guid Resolve(Guid requested, Guid? turnId)
    {
        if (requested != Guid.Empty)
        {
            return requested;
        }

        if (turnId.HasValue && turnId.Value != Guid.Empty)
        {
            return turnId.Value;
        }

        return Guid.NewGuid();
    }
}

/// <summary>Input for posting a visitor message via <see cref="IChatIntegrationService"/>.</summary>
public class PostVisitorMessageInput
{
    [Required]
    public Guid SessionId { get; set; }

    [Required]
    [StringLength(ChatConsts.MaxMessageBodyLength)]
    public string Body { get; set; } = string.Empty;

    [StringLength(ChatConsts.MaxAnonymousVisitorIdLength)]
    public string? AnonymousVisitorId { get; set; }

    public ChatMessageMetadataModel? Metadata { get; set; }

    public List<Guid> AttachmentFileIds { get; set; } = new();
}

/// <summary>Input for posting an operator/user message via <see cref="IChatIntegrationService"/>.</summary>
public class PostOperatorMessageInput
{
    public List<Guid> AttachmentFileIds { get; set; } = new();

    public ExtraPropertyDictionary ExtraProperties { get; set; } = new();

    [Required]
    public Guid SessionId { get; set; }

    [Required]
    [StringLength(ChatConsts.MaxMessageBodyLength)]
    public string Body { get; set; } = string.Empty;

    public Guid? SenderUserId { get; set; }

    public Guid? ClientMessageId { get; set; }

    public AccessMode AccessMode { get; set; } = AccessMode.Internal;

    public bool IsInternal { get; set; }
}

public class PostOwnedMessageInput
{
    public ExtraPropertyDictionary ExtraProperties { get; set; } = new();

    [Required]
    public Guid SessionId { get; set; }

    [Required]
    [StringLength(ChatConsts.MaxMessageBodyLength)]
    public string Body { get; set; } = string.Empty;

    public bool IsInternal { get; set; }
}

/// <summary>Input for updating a chat session title via <see cref="IChatIntegrationService"/>.</summary>
public class UpdateChatSessionTitleInput
{
    [Required]
    [StringLength(ChatConsts.MaxTitleLength)]
    public string Title { get; set; } = string.Empty;
}
