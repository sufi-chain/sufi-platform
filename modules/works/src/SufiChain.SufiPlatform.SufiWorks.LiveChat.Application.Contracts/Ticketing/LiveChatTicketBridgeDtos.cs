namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ticketing;

/// <summary>
/// Outcome of an attempt to create a ticket from a LiveChat session. LiveChat-local and
/// reduced (id + number + subject) so the LiveChat module never depends on the Ticketing
/// module types. When <see cref="IsAvailable"/> is false, Ticketing is absent/uninstalled
/// and the operator toolbar button should be disabled (Phase 10.3).
/// </summary>
public class CreatedTicketFromChatResult
{
    /// <summary>True when a ticketing backend is installed and produced a ticket.</summary>
    public bool IsAvailable { get; set; }

    /// <summary>True when a ticket was created in this call.</summary>
    public bool Created { get; set; }

    public Guid? TicketId { get; set; }
    public string? TicketNumber { get; set; }
    public string? Subject { get; set; }

    /// <summary>Human-readable message for the operator console (success or degradation reason).</summary>
    public string? Message { get; set; }
}

/// <summary>
/// LiveChat-local input for creating a ticket from a chat session. The host-side bridge
/// maps this onto the Ticketing <c>CreateTicketFromChatInput</c> when M2 is present.
/// </summary>
public class CreateTicketFromChatInput
{
    public Guid SessionProfileId { get; set; }

    /// <summary>Operator-provided subject; defaults to a session-derived subject when blank.</summary>
    public string? Subject { get; set; }

    /// <summary>Operator-provided notes appended to the description; blank = transcript-only.</summary>
    public string? Notes { get; set; }

    public Guid? CategoryId { get; set; }
    public Guid? RequesterUserId { get; set; }
}
