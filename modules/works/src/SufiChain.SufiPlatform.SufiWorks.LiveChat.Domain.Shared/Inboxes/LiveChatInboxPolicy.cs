namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

/// <summary>
/// Effective, resolved policy snapshot for an inbox — what the widget/public API and
/// the handoff orchestrator need to make a decision. Pure data record (no behavior) living in Domain.Shared so both the Domain resolver and Application.Contracts can reference it.
/// </summary>
public sealed record LiveChatInboxPolicy
{
    public required Guid InboxId { get; init; }
    public required Guid ProjectId { get; init; }

    /// <summary>Tenant that owns the inbox. Null is a host inbox. Visitor calls switch to this tenant before writing.</summary>
    public Guid? TenantId { get; init; }
    public required bool AllowAnonymous { get; init; }
    public required bool RequireContactBeforeChat { get; init; }

    /// <summary>Visitor contact-gate heading. Empty uses localization default.</summary>
    public string? ContactFormTitle { get; init; }

    /// <summary>Visitor contact-gate hint. Empty uses localization default.</summary>
    public string? ContactFormHint { get; init; }

    /// <summary>Plain-text widget starter. Null means the visitor sees no static welcome.</summary>
    public string? StarterText { get; init; }

    public required bool AiEnabled { get; init; }

    /// <summary>Resolved AI workspace id from inbox or project hooshvare binding.</summary>
    public Guid? AiWorkspaceId { get; init; }

    /// <summary>Display-only workspace label resolved from <see cref="AiWorkspaceId"/>.</summary>
    public string? AiWorkspaceDisplayName { get; init; }

    public Guid? DefaultAiHooshvareId { get; init; }
    public required LiveChatInitialHandoffMode InitialHandoffMode { get; init; }
    public required bool AllowOperatorToAiHandoff { get; init; }
    public required bool AllowAiToOperatorHandoff { get; init; }
    public required bool AllowCreateTicket { get; init; }
    public required bool AutoCreateTicketOnClose { get; init; }

    /// <summary>When true, the visitor may rate the closed session. Off leaves close as it is today.</summary>
    public bool PostCloseRatingEnabled { get; init; }
    public IReadOnlyList<string> AllowedOrigins { get; init; } = Array.Empty<string>();

    public bool AllowComposerEmoji { get; init; } = true;
    public bool AllowComposerAudio { get; init; }
    public bool AllowComposerAttachment { get; init; }
    public bool AllowComposerModelSelector { get; init; }
    public bool AllowComposerContext { get; init; }

    /// <summary>Inbox brand colour for the visitor frame (validated hex, #464). Null uses the theme primary.</summary>
    public string? PrimaryColor { get; init; }

    /// <summary>Text colour on the brand colour (validated hex, #464).</summary>
    public string? TextColor { get; init; }

    /// <summary>Bound hooshvare key for visitor shortcut prompts. Empty when AI is not bound.</summary>
    public string? HooshvareKey { get; init; }

    /// <summary>Raw shortcut document for the bound hooshvare. Localized before it reaches the visitor.</summary>
    public string? ShortcutPromptsJson { get; init; }

    /// <summary>SufiForms definition filled in the visitor chat. Null keeps today's contact gate only.</summary>
    public Guid? IntakeFormDefinitionId { get; init; }

    /// <summary>When true, and the tenant feature is on, the visitor picks a language before chat.</summary>
    public bool LanguageStepEnabled { get; init; }

    /// <summary>Language codes offered by the language step. Empty leaves the step inactive.</summary>
    public IReadOnlyList<string> OfferedLanguages { get; init; } = Array.Empty<string>();
}
