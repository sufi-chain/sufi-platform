using Volo.Abp.Domain;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiCMS.Features;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

using SufiChain.SufiPlatform.UI;

namespace SufiChain.SufiPlatform.SufiCMS;

[DependsOn(
    typeof(AbpDddDomainSharedModule),
    typeof(SufiUiDomainSharedModule),
    typeof(SufiFeaturesModule))]
public class SufiCMSDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
            options.FileSets.AddEmbedded<SufiCMSDomainSharedModule>());

        Configure<AbpLocalizationOptions>(options =>
            options.Resources
                .Add<SufiCMSResource>("en")
                .AddBaseTypes(typeof(SufiChain.SufiPlatform.UI.Localization.SufiFrameworkResource))
                .AddVirtualJson("/Localization/Cms"));

        Configure<AbpExceptionLocalizationOptions>(options =>
            options.MapCodeNamespace(CMSErrorCodes.Namespace, typeof(SufiCMSResource)));
    }
}
