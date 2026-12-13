using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

/// <summary>
/// Application service contract for managing CRM contacts.
/// </summary>
public interface IContactAppService : IApplicationService
{
    /// <summary>Retrieves a single contact by id.</summary>
    Task<ContactDto> GetAsync(Guid id);

    /// <summary>Returns a filtered, paged list of contacts.</summary>
    Task<PagedResultDto<ContactDto>> GetListAsync(GetContactsInput input);

    /// <summary>Creates a new contact.</summary>
    Task<ContactDto> CreateAsync(CreateUpdateContactDto input);

    /// <summary>Updates an existing contact.</summary>
    Task<ContactDto> UpdateAsync(Guid id, CreateUpdateContactDto input);

    /// <summary>Deletes a contact.</summary>
    Task DeleteAsync(Guid id);

    /// <summary>Generates a short-link invitation and dispatches the invitation notification.</summary>
    Task SendInvitationAsync(Guid id);

    /// <summary>Revokes the active invitation for a contact.</summary>
    Task RevokeInvitationAsync(Guid id);

    /// <summary>Revokes the current invitation (if active) and sends a fresh invitation.</summary>
    Task ResendInvitationAsync(Guid id);

    /// <summary>Bulk imports contacts from CSV content.</summary>
    Task<ContactImportResultDto> ImportAsync(string csvContent);
}
