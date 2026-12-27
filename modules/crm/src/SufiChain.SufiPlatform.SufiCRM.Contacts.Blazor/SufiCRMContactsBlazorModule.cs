using SufiChain.SufiPlatform.SufiWorks.LiveChat;
using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Blazor.Public;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Menus;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

[DependsOn(
    typeof(SufiCRMContactsApplicationContractsModule),
    typeof(SufiComBlazorPublicModule),
    typeof(HelpDeskLiveChatApplicationContractsModule),
    typeof(SufiSettingsBlazorModule)
)]
public class SufiCRMContactsBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new ContactsMenuContributor());
        });

        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(SufiCRMContactsBlazorModule).Assembly);
        });

        Configure<SettingsComponentOptions>(options =>
        {
            options.Contributors.Add(new ContactInvitationSettingsGroupContributor());
        });
    }
}
