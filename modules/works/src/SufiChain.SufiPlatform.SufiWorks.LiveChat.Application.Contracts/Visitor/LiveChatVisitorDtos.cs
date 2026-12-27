using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiWorks.LiveChat;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Volo.Abp.Data;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

/// <summary>
/// Resolved inbox shown to the visitor widget before a session starts. Carries only the
/// fields the widget needs to render the shell + honor the initial handoff strategy — never
/// embed tokens, workspace names, API keys, or operator identities.
/// </summary>
public class LiveChatVisitorInboxDto
{
    public Guid InboxId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool AllowAnonymous { get; set; }
    public bool RequireContactBeforeChat { get; set; }
    /// <summary>Visitor contact-gate heading. Empty uses localization default.</summary>
    public string? ContactFormTitle { get; set; }
    /// <summary>Visitor contact-gate hint. Empty uses localization default.</summary>
    public string? ContactFormHint { get; set; }
    public bool AiEnabled { get; set; }
    /// <summary>Visitor-facing initial mode (greeting vs waiting vs agent-connect).</summary>
    public int InitialHandoffMode { get; set; }
    public string? WelcomeMessage { get; set; }
    public bool AllowComposerEmoji { get; set; } = true;
    public bool AllowComposerAudio { get; set; }
    public bool AllowComposerAttachment { get; set; }
    public bool AllowComposerModelSelector { get; set; }
    public bool AllowComposerContext { get; set; }
    /// <summary>Inbox brand colour for the chat frame (validated hex, #464). Null uses the theme primary.</summary>
    public string? PrimaryColor { get; set; }
    /// <summary>Text colour on the brand colour (validated hex, #464).</summary>
    public string? TextColor { get; set; }
    /// <summary>Hooshvare id for the visitor model selector. Empty when AI is not bound.</summary>
    public Guid? HooshvareId { get; set; }
    /// <summary>Workspace id for the visitor model selector. Empty when AI is not bound.</summary>
    public Guid? WorkspaceId { get; set; }

    /// <summary>HelpDesk project that owns this inbox. The visitor uses it to start ticket intake.</summary>
    public Guid ProjectId { get; set; }

    /// <summary>Localized shortcut prompts for the bound hooshvare.</summary>
    public List<string> ShortcutPrompts { get; set; } = new();
    /// <summary>
    /// Header counterpart before a session starts: AI assistant when the inbox
    /// starts with AI, otherwise team availability (no operator user ids).
    /// </summary>
    public LiveChatVisitorAgentDto Agent { get; set; } = new();

    /// <summary>
    /// True only when the tenant feature is on and this inbox asks for a language.
    /// Off leaves the widget as it is today.
    /// </summary>
    public bool LanguageStepEnabled { get; set; }

    /// <summary>Language codes the visitor may pick. Persian and English come first when present.</summary>
    public List<string> OfferedLanguages { get; set; } = new();

    /// <summary>
    /// Published SufiForms definition to fill before chat. Empty when intake is off.
    /// </summary>
    public Guid? IntakeFormDefinitionId { get; set; }

    /// <summary>When true, the closed visitor sees a rating prompt. Off keeps today's close.</summary>
    public bool PostCloseRatingEnabled { get; set; } = true;
}

/// <summary>
/// Result of starting a visitor session. The widget persists <see cref="SessionProfileId"/>
/// + <see cref="ChatSessionId"/> in localStorage (anonymous) or relies on the auth cookie.
/// </summary>
public class LiveChatVisitorSessionDto
{
    public Guid SessionProfileId { get; set; }
    public Guid ChatSessionId { get; set; }
    public int HandoffMode { get; set; }
    /// <summary>
    /// Stable anonymous visitor id stored with the chat participant. The widget persists it
    /// so later messages match that participant. Empty for authenticated visitors.
    /// </summary>
    public string? AnonymousVisitorId { get; set; }

    /// <summary>CRM contact linked while the session was opened. Empty when the visitor did not identify.</summary>
    public Guid? ContactId { get; set; }

    /// <summary>Initial visitor-facing message based on the inbox InitialHandoffMode.</summary>
    public string? InitialMessage { get; set; }
    /// <summary>Assigned operator / AI / team presence for the header (no operator user ids).</summary>
    public LiveChatVisitorAgentDto Agent { get; set; } = new();
}

/// <summary>
/// Visitor-safe agent header projection. Never includes operator user ids.
/// <see cref="PresenceStatus"/> mirrors <c>LiveChatOperatorPresenceStatus</c>.
/// </summary>
public class LiveChatVisitorAgentDto
{
    public string DisplayName { get; set; } = string.Empty;
    public int PresenceStatus { get; set; }
    public bool IsAssignedOperator { get; set; }
    public bool IsAi { get; set; }
}

public class StartVisitorSessionInput
{
    /// <summary>Opaque token the widget presents (resolves the inbox). Required.</summary>
    public string EmbedToken { get; set; } = string.Empty;
    public string? VisitorDisplayName { get; set; }
    /// <summary>Client-generated stable id for anonymous continuity across reloads.</summary>
    public string? AnonymousVisitorId { get; set; }

    /// <summary>CRM invitation token when the visitor opened an onboarding link.</summary>
    public string? InvitationToken { get; set; }

    /// <summary>
    /// Culture the widget is rendered in (for example <c>fa</c>). sufi-chain#386: the
    /// opening AI prompt used the background worker's culture and greeted Persian
    /// visitors in English. The widget passes its culture so the AI turn can localize.
    /// </summary>
    [StringLength(16)]
    public string? Culture { get; set; }

    /// <summary>CRM contact created via <see cref="SubmitVisitorContactInput"/> or with this call.</summary>
    public Guid? ContactId { get; set; }

    /// <summary>
    /// Visitor form name. Together with <see cref="Surname"/> and <see cref="PhoneNumber"/>,
    /// the contact is upserted in this call so a failed session does not leave a committed contact.
    /// </summary>
    [StringLength(128)]
    public string? FirstName { get; set; }

    [StringLength(128)]
    public string? Surname { get; set; }

    [StringLength(32)]
    public string? PhoneNumber { get; set; }

    /// <summary>Answers collected by the form-driven intake. Empty when the inbox has no intake.</summary>
    public List<LiveChatIntakeAnswerInput> IntakeAnswers { get; set; } = new();

    /// <summary>Completed project ticket-intake draft. Required when that project configured intake.</summary>
    public Guid? TicketIntakeDraftId { get; set; }
}

public class LiveChatIntakeAnswerInput
{
    [StringLength(128)]
    public string FieldKey { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Text { get; set; }

    [StringLength(256)]
    public string? SelectedOptionKey { get; set; }

    public bool IsCustomAnswer { get; set; }
}

public class LiveChatIntakeProgressInput
{
    [Required]
    public string EmbedToken { get; set; } = string.Empty;

    public List<LiveChatIntakeAnswerInput> Answers { get; set; } = new();
}

public class LiveChatIntakeOptionDto
{
    public string Key { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
}

public class LiveChatIntakeQuestionDto
{
    public string FieldKey { get; set; } = string.Empty;

    public string Prompt { get; set; } = string.Empty;

    public bool IsRequired { get; set; }

    public bool AllowCustomAnswer { get; set; }

    public List<LiveChatIntakeOptionDto> Options { get; set; } = new();
}

public class LiveChatIntakeProgressDto
{
    public bool IsComplete { get; set; }

    public LiveChatIntakeQuestionDto? Question { get; set; }
}

public class SubmitVisitorContactInput
{
    [Required]
    public string EmbedToken { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string Surname { get; set; } = string.Empty;

    [Required]
    [StringLength(32)]
    public string PhoneNumber { get; set; } = string.Empty;
}

public class LiveChatVisitorContactDto
{
    public Guid ContactId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? Surname { get; set; }
    public string? PhoneNumber { get; set; }
}

public class RequestHumanInput
{
    [System.ComponentModel.DataAnnotations.Required]
    public string EmbedToken { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    public Guid ChatSessionId { get; set; }

    public string? AnonymousVisitorId { get; set; }
}

public class SendVisitorMessageInput
{
    [System.ComponentModel.DataAnnotations.Required]
    public Guid ChatSessionId { get; set; }

    /// <summary>Optional when attachments or location/voice metadata are present.</summary>
    public string? Body { get; set; }

    public string? AnonymousVisitorId { get; set; }

    public ChatMessageMetadataModel? Metadata { get; set; }

    public List<Guid> AttachmentFileIds { get; set; } = new();
}

/// <summary>
/// Visitor transcript message. It carries the rendered body and omits tenant, sender user id, and audit identity.
/// </summary>
public class LiveChatVisitorMessageDto
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public string Body { get; set; } = string.Empty;
    public ChatMessageSenderKind SenderKind { get; set; }
    public string? AnonymousVisitorId { get; set; }
    public DateTime CreationTime { get; set; }
    public List<Guid> AttachmentFileIds { get; set; } = new();
    public ExtraPropertyDictionary ExtraProperties { get; set; } = new();
}

/// <summary>Visitor-facing transcript slice (poll result). Excludes internal messages.</summary>
public class LiveChatVisitorTranscriptDto
{
    public Guid ChatSessionId { get; set; }
    public int HandoffMode { get; set; }
    /// <summary>True when the operator/admin closed the session; visitor UI should clear localStorage.</summary>
    public bool IsClosed { get; set; }
    /// <summary>Newest message id the widget has rendered; pass back to paginate.</summary>
    public List<LiveChatVisitorMessageDto> Messages { get; set; } = new();
    /// <summary>Current assigned operator / AI / team presence (refreshed on each poll).</summary>
    public LiveChatVisitorAgentDto Agent { get; set; } = new();
}

public class SubmitVisitorRatingInput
{
    public Guid ChatSessionId { get; set; }

    public string? VisitorToken { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(LiveChatConsts.MaxVisitorRatingCommentLength)]
    public string? Comment { get; set; }
}
