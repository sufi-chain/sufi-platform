using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Permissions;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

/// <summary>
/// Staff contact lookup and create. A form submission is not a contact until this tool is called.
/// </summary>
[Authorize]
public class ContactAgentMcpAppService : SufiApplicationService
{
    private readonly IContactAppService _contacts;

    public ContactAgentMcpAppService(IContactAppService contacts)
    {
        _contacts = contacts;
    }

    [SufiAiMcpTool(
        "crm.search_contacts",
        "Finds a customer by name, phone, or email before creating another one.",
        Category = "CRM",
        RequiresPermission = true,
        PermissionName = ContactsPermissions.Contacts.Default,
        ReadOnly = true,
        Effect = AgentActionEffect.Read)]
    public virtual async Task<string> SearchAsync(string words)
    {
        var page = await _contacts.GetListAsync(new GetContactsInput
        {
            Keyword = words,
            MaxResultCount = 10
        });
        if (page.Items.Count == 0)
        {
            return "No matching customer.";
        }

        return string.Join("; ", page.Items.Select(item => item.Id + " " + item.DisplayName + " " + item.PhoneNumber));
    }

    [SufiAiMcpTool(
        "crm.create_contact",
        "Creates a customer only after search found nobody with the same phone or name. Does not send an invitation.",
        Category = "CRM",
        RequiresPermission = true,
        PermissionName = ContactsPermissions.Contacts.Create,
        Effect = AgentActionEffect.Write)]
    public virtual async Task<string> CreateAsync(string displayName, string? phoneNumber, string? email)
    {
        if (!string.IsNullOrWhiteSpace(phoneNumber))
        {
            var existing = await _contacts.GetListAsync(new GetContactsInput
            {
                Keyword = phoneNumber,
                MaxResultCount = 5
            });
            var match = existing.Items.FirstOrDefault();
            if (match != null)
            {
                return "Already exists: " + match.Id;
            }
        }

        var contact = await _contacts.CreateAsync(new CreateUpdateContactDto
        {
            DisplayName = displayName,
            PhoneNumber = phoneNumber,
            Email = email
        });
        return contact.Id.ToString();
    }
}
