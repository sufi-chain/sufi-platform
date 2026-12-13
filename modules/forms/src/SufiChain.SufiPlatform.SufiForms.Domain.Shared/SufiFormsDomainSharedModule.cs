using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiForms.Features;
using SufiChain.SufiPlatform.SufiForms.Localization;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.SufiForms.Settings;
using SufiChain.SufiPlatform.UI;
using Volo.Abp.Domain;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;
using Volo.Abp.VirtualFileSystem;

namespace SufiChain.SufiPlatform.SufiForms;

[DependsOn(
    typeof(AbpDddDomainSharedModule),
    typeof(SufiUiDomainSharedModule),
    typeof(SufiFeaturesModule))]
public class SufiFormsDomainSharedModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        SufiFormsGlobalFeatureConfigurator.Configure();
        SufiFormsModuleExtensionConfigurator.Configure();
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
            options.FileSets.AddEmbedded<SufiFormsDomainSharedModule>());

        Configure<AbpLocalizationOptions>(options =>
            options.Resources
                .Add<SufiFormsResource>("en")
                .AddBaseTypes(typeof(SufiChain.SufiPlatform.UI.Localization.SufiFrameworkResource))
                .AddVirtualJson("/Localization/SufiForms"));

        Configure<AbpExceptionLocalizationOptions>(options =>
            options.MapCodeNamespace(SufiFormsErrorCodes.Namespace, typeof(SufiFormsResource)));
    }
}
