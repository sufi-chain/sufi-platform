using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Permissions;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiCRM.Components;

/// <summary>
/// Loads contacts for deal and activity pickers.
/// Listing needs SufiCRM.Contacts. Saving without a contact does not.
/// </summary>
internal static class CrmContactPicker
{
    public static async Task<List<ContactDto>> LoadAsync(
        IContactAppService contacts,
        Func<string, Task<bool>> isGranted)
    {
        if (!await isGranted(ContactsPermissions.Contacts.Default))
        {
            return [];
        }

        try
        {
            var result = await contacts.GetListAsync(new GetContactsInput
            {
                MaxResultCount = LimitedResultRequestDto.MaxMaxResultCount,
                SkipCount = 0
            });
            return result.Items.ToList();
        }
        catch (AbpAuthorizationException)
        {
            return [];
        }
    }
}
