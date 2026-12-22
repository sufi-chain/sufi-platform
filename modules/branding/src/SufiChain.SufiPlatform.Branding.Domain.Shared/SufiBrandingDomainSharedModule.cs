using Volo.Abp.Domain;
using SufiChain.SufiPlatform.Branding.Localization;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.Settings.Localization;
using SufiChain.SufiPlatform.Validation;
using SufiChain.SufiPlatform.Validation.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.Validation;
using Volo.Abp.VirtualFileSystem;

namespace SufiChain.SufiPlatform.Branding;

[DependsOn(
    typeof(AbpDddDomainSharedModule),
    typeof(SufiValidationModule),
    typeof(SufiSettingsDomainSharedModule)
)]
public class SufiBrandingDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<SufiBrandingDomainSharedModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<SufiBrandingResource>("en")
                .AddBaseTypes(typeof(SufiValidationResource), typeof(SufiSettingsResource))
                .AddVirtualJson("/Localization/Branding");
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
        {
            options.MapCodeNamespace("Branding", typeof(SufiBrandingResource));
        });
    }
}
