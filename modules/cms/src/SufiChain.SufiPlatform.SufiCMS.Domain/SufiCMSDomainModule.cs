using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.Menus;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.Tags;
using Volo.Abp.Modularity;
using Volo.Abp.Domain;

namespace SufiChain.SufiPlatform.SufiCMS;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(SufiMenusDomainModule),
    typeof(SufiTagsDomainModule),
    typeof(SufiFileManagerDomainModule),
    typeof(SufiCMSDomainSharedModule))]
public class SufiCMSDomainModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        MenuLocalizationRegistry.RegisterContextType(CMSConsts.MenuContextType, "SufiCMS");
    }
}
