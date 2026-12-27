using SufiChain.SufiPlatform.SufiWorks.Localization;
using SufiChain.SufiPlatform.Validation;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

using Volo.Abp.Domain;
using SufiChain.SufiPlatform.UI;

namespace SufiChain.SufiPlatform.SufiWorks;

[DependsOn(
    typeof(SufiUiDomainSharedModule),
    typeof(SufiValidationModule),
    typeof(AbpDddDomainSharedModule)
)]
public class HelpDeskDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<HelpDeskDomainSharedModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<HelpDeskResource>("en")
                .AddBaseTypes(typeof(SufiChain.SufiPlatform.UI.Localization.SufiFrameworkResource))
                .AddVirtualJson("/Localization/HelpDesk");
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
        {
            options.MapCodeNamespace(HelpDeskErrorCodes.Namespace, typeof(HelpDeskResource));
        });
    }
}
