using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Controllers;

[Area(ContactsAreaNames.ModuleName)]
[RemoteService(Name = ContactsAreaNames.ModuleName)]
[Route("api/crm/contacts")]
public class ContactController : SufiControllerBase, IContactAppService
{
    private readonly IContactAppService _contactAppService;

    public ContactController(IContactAppService contactAppService)
    {
        _contactAppService = contactAppService;
    }

    [HttpGet("{id:guid}")]
    public virtual Task<ContactDto> GetAsync(Guid id) => _contactAppService.GetAsync(id);

    [HttpGet]
    public virtual Task<PagedResultDto<ContactDto>> GetListAsync(GetContactsInput input) => _contactAppService.GetListAsync(input);

    [HttpPost]
    public virtual Task<ContactDto> CreateAsync(CreateUpdateContactDto input) => _contactAppService.CreateAsync(input);

    [HttpPut("{id:guid}")]
    public virtual Task<ContactDto> UpdateAsync(Guid id, CreateUpdateContactDto input) => _contactAppService.UpdateAsync(id, input);

    [HttpDelete("{id:guid}")]
    public virtual Task DeleteAsync(Guid id) => _contactAppService.DeleteAsync(id);

    [HttpPost("{id:guid}/send-invitation")]
    public virtual Task SendInvitationAsync(Guid id) => _contactAppService.SendInvitationAsync(id);

    [HttpPost("{id:guid}/revoke-invitation")]
    public virtual Task RevokeInvitationAsync(Guid id) => _contactAppService.RevokeInvitationAsync(id);

    [HttpPost("{id:guid}/resend-invitation")]
    public virtual Task ResendInvitationAsync(Guid id) => _contactAppService.ResendInvitationAsync(id);

    [HttpPost("import")]
    public virtual Task<ContactImportResultDto> ImportAsync([FromBody] string csvContent) => _contactAppService.ImportAsync(csvContent);
}
