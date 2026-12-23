using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

public class ContactDto : AuditedEntityDto<Guid>
{
    public Guid? UserIdentityId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? Surname { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? LocationLabel { get; set; }
    public string? InvitationToken { get; set; }
    public string? InvitationShortUrl { get; set; }
    public DateTime? InvitationSentAt { get; set; }
    public DateTime? InvitationExpiresAt { get; set; }
    public DateTime? InvitationRevokedAt { get; set; }
    public bool IsInvitationActive { get; set; }
    public DateTime? OnboardedAt { get; set; }
}
