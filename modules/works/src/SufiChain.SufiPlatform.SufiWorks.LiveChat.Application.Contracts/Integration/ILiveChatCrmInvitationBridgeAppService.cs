using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;

/// <summary>
/// Optional CRM invitation / visitor-contact bridge consumed by LiveChat visitor and
/// operator flows. Implemented by the CRM Contacts module when present in the host.
/// </summary>
public interface ILiveChatCrmInvitationBridgeAppService : IApplicationService
{
    Task<LiveChatCrmInvitationContextDto> ValidateInvitationAsync(string invitationToken);

    /// <summary>Create or upsert a CRM contact from anonymous visitor pre-chat fields.</summary>
    Task<LiveChatCrmInvitationContextDto> CreateVisitorContactAsync(CreateLiveChatVisitorContactInput input);

    /// <summary>Load visitor-safe contact context by id (no secrets).</summary>
    Task<LiveChatCrmInvitationContextDto> GetContactAsync(Guid contactId);

    /// <summary>Send / resend CRM invitation for an existing contact.</summary>
    Task SendInvitationForContactAsync(Guid contactId, string? embedTokenOverride = null);

    /// <summary>
    /// Create an identity user for the contact, SMS credentials, and link the contact.
    /// </summary>
    Task<LiveChatCrmCreateUserResultDto> CreateUserAndSendCredentialsAsync(CreateLiveChatVisitorUserInput input);
}

/// <summary>
/// Contact context resolved from a CRM invitation token or visitor lead for LiveChat.
/// </summary>
public class LiveChatCrmInvitationContextDto
{
    public Guid ContactId { get; set; }

    public Guid? TenantId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string? FirstName { get; set; }

    public string? Surname { get; set; }

    public string? Category { get; set; }

    public string? PhoneNumber { get; set; }

    public string? TenantName { get; set; }

    public string InvitationToken { get; set; } = string.Empty;

    public Guid? UserIdentityId { get; set; }

    public bool IsOnboarded { get; set; }
}

public class CreateLiveChatVisitorContactInput
{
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

public class CreateLiveChatVisitorUserInput
{
    [Required]
    public Guid ContactId { get; set; }

    /// <summary>Optional username; when empty, derived from phone digits.</summary>
    [StringLength(256)]
    public string? UserName { get; set; }
}

public class LiveChatCrmCreateUserResultDto
{
    public Guid UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public Guid ContactId { get; set; }
}
