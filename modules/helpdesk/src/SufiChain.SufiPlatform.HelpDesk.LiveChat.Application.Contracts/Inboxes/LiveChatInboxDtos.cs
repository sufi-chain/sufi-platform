using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

public class LiveChatInboxConfigDto : EntityDto<Guid>
{
    public Guid? TenantId { get; set; }
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool AllowAnonymous { get; set; }
    public bool RequireContactBeforeChat { get; set; }
    public bool AiEnabled { get; set; }

    /// <summary>Whether a visitor can actually reach the hooshvare. Off when AI is off.</summary>
    public LiveChatAiReachability AiReachability { get; set; }

    /// <summary>Reason code when <see cref="AiReachability"/> is Unreachable.</summary>
    public string? AiReachabilityReason { get; set; }

    /// <summary>Tenant setting copied so the editor can recompute reachability as the form changes.</summary>
    public bool RequireOperatorForAnonymousAi { get; set; } = true;

    public Guid? DefaultAiHooshvareId { get; set; }

    /// <summary>Effective workspace id resolved at read time (inbox override or project fallback).</summary>
    public Guid? EffectiveAiWorkspaceId { get; set; }

    /// <summary>Display-only workspace label resolved at read time.</summary>
    public string? EffectiveAiWorkspaceName { get; set; }

    /// <summary>Effective hooshvare display name resolved at read time.</summary>
    public string? EffectiveAiHooshvareName { get; set; }

    /// <summary>Whether the inbox uses the project LiveChat hooshvare assignment.</summary>
    public bool UsesProjectAiFallback { get; set; }

    public List<string> AllowedOrigins { get; set; } = new();

    /// <summary>Opaque token the widget presents. Rotatable. Returned to operators only.</summary>
    public string EmbedToken { get; set; } = string.Empty;

    public int? MaxAiRepliesPerSession { get; set; }
    public int? MaxAiTokensPerSession { get; set; }
    public long? MaxAttachmentBytesPerSession { get; set; }

    public LiveChatInitialHandoffMode InitialHandoffMode { get; set; }
    public bool AllowOperatorToAiHandoff { get; set; }
    public bool AllowAiToOperatorHandoff { get; set; }
    public bool AllowCreateTicket { get; set; }
    public bool AutoCreateTicketOnClose { get; set; }

    public LiveChatWidgetOptions WidgetOptions { get; set; } = LiveChatWidgetOptions.CreateDefault();

    /// <summary>SufiForms intake form. Null when this inbox has no intake form.</summary>
    public Guid? IntakeFormDefinitionId { get; set; }

    /// <summary>Language step. Off unless the inbox turns it on.</summary>
    public bool LanguageStepEnabled { get; set; }

    /// <summary>Culture codes offered to visitors. Empty when none are configured.</summary>
    public List<string> OfferedLanguages { get; set; } = new();

    /// <summary>True only for the inbox stored in SufiHelpDesk.LiveChat.DefaultInboxId.</summary>
    public bool IsDefaultForPublicPage { get; set; }

    public DateTime CreationTime { get; set; }
    public Guid? CreatorId { get; set; }
    public DateTime? LastModificationTime { get; set; }
    public Guid? LastModifierId { get; set; }
}

public class LiveChatDefaultInboxChoiceDto
{
    public Guid Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public bool AiEnabled { get; set; }
    public LiveChatInitialHandoffMode InitialHandoffMode { get; set; }
    public bool WarnsAnonymousVisitorsSeeTeamOnly { get; set; }
}

public class LiveChatPublishedIntakeFormDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
}

public class GetLiveChatInboxesInput : PagedAndSortedResultRequestDto
{
    /// <summary>Required scope: inboxes are project-owned.</summary>
    public Guid ProjectId { get; set; }
    public bool IncludeInactive { get; set; }
}

public class CreateLiveChatInboxInput
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool AllowAnonymous { get; set; }
    public bool RequireContactBeforeChat { get; set; } = true;
    public bool AiEnabled { get; set; }
    public Guid? DefaultAiHooshvareId { get; set; }
    public List<string> AllowedOrigins { get; set; } = new();

    public LiveChatInitialHandoffMode InitialHandoffMode { get; set; } = LiveChatInitialHandoffMode.StartWithQueue;
    public bool AllowOperatorToAiHandoff { get; set; } = true;
    public bool AllowAiToOperatorHandoff { get; set; } = true;
    public bool AllowCreateTicket { get; set; } = true;
    public bool AutoCreateTicketOnClose { get; set; } = false;

    public int? MaxAiRepliesPerSession { get; set; }
    public int? MaxAiTokensPerSession { get; set; }
    public long? MaxAttachmentBytesPerSession { get; set; }

    public LiveChatWidgetOptions WidgetOptions { get; set; } = LiveChatWidgetOptions.CreateDefault();

    public Guid? IntakeFormDefinitionId { get; set; }

    public bool LanguageStepEnabled { get; set; }

    public List<string> OfferedLanguages { get; set; } = new();
}

public class UpdateLiveChatInboxInput
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool AllowAnonymous { get; set; }
    public bool RequireContactBeforeChat { get; set; } = true;
    public bool AiEnabled { get; set; }
    public Guid? DefaultAiHooshvareId { get; set; }
    public List<string> AllowedOrigins { get; set; } = new();

    public LiveChatInitialHandoffMode InitialHandoffMode { get; set; } = LiveChatInitialHandoffMode.StartWithQueue;
    public bool AllowOperatorToAiHandoff { get; set; } = true;
    public bool AllowAiToOperatorHandoff { get; set; } = true;
    public bool AllowCreateTicket { get; set; } = true;
    public bool AutoCreateTicketOnClose { get; set; } = false;

    public int? MaxAiRepliesPerSession { get; set; }
    public int? MaxAiTokensPerSession { get; set; }
    public long? MaxAttachmentBytesPerSession { get; set; }

    public LiveChatWidgetOptions WidgetOptions { get; set; } = LiveChatWidgetOptions.CreateDefault();

    public Guid? IntakeFormDefinitionId { get; set; }

    public bool LanguageStepEnabled { get; set; }

    public List<string> OfferedLanguages { get; set; } = new();
}
