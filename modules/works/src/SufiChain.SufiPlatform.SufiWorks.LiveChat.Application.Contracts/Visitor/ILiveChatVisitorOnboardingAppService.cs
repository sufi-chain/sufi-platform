using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Visitor;

/// <summary>
/// Operator-facing CRM onboarding actions for a LiveChat session's linked contact.
/// </summary>
public interface ILiveChatVisitorOnboardingAppService : IApplicationService
{
    Task<LiveChatCrmInvitationContextDto?> GetSessionContactAsync(Guid sessionProfileId);

    Task SendInvitationAsync(Guid sessionProfileId);

    Task<LiveChatCrmCreateUserResultDto> CreateUserAndSendCredentialsAsync(CreateLiveChatSessionUserInput input);
}

public class CreateLiveChatSessionUserInput
{
    [Required]
    public Guid SessionProfileId { get; set; }

    [StringLength(256)]
    public string? UserName { get; set; }
}
