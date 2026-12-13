using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Components;

public abstract class ContactsComponentBase : SufiComponentBase
{
    protected ContactsComponentBase()
    {
        LocalizationResource = typeof(ContactsResource);
    }

    [Inject] protected IContactAppService ContactAppService { get; set; } = default!;
}
