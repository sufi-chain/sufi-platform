using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

/// <summary>
/// Anonymous bridge used by LiveChat visitor flows to validate CRM invitation tokens.
/// </summary>
public interface IContactOnboardingBridgeAppService : IApplicationService
{
    Task<ContactOnboardingBridgeContextDto> ValidateInvitationAsync(string invitationToken);
}
