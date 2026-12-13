using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Menus;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiCRM;

[DependsOn(
    typeof(SufiCRMApplicationContractsModule),
    typeof(SufiCRMContactsBlazorModule)
)]
public class SufiCRMBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new CrmDealMenuContributor());
        });

        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(SufiCRMBlazorModule).Assembly);
        });
    }
}
