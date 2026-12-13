using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.FileManager.Blazor.Public;
using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.Branding.Blazor.Menus;
using SufiChain.SufiPlatform.Branding.Blazor.Settings;
using SufiChain.SufiPlatform.UI.Navigation;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.Branding.Blazor;

[DependsOn(
    typeof(SufiBrandingApplicationContractsModule),
    typeof(SufiSettingsBlazorModule),
    typeof(SufiFileManagerBlazorPublicModule)
)]
public class SufiBrandingBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SufiNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new BrandingMenuContributor());
        });

        Configure<SettingsComponentOptions>(options =>
        {
            options.Contributors.Add(new TenantBrandingSettingsGroupContributor());
        });
    }
}