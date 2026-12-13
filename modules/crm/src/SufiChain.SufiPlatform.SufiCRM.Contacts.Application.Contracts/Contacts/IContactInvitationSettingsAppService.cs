using SufiChain.SufiPlatform.Application.Services;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts
{
    /// <summary>
    /// Manages tenant-wide CRM invitation settings including the onboarding LiveChat inbox.
    /// </summary>
    public interface IContactInvitationSettingsAppService : IApplicationService
    {
        Task<ContactInvitationSettingsDto> GetAsync();

        Task<ContactInvitationSettingsDto> UpdateAsync(UpdateContactInvitationSettingsDto input);
    }
}
