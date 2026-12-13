using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Validation;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

using Volo.Abp.Domain;
using SufiChain.SufiPlatform.UI;

namespace SufiChain.SufiPlatform.SufiCom;

[DependsOn(
    typeof(SufiUiDomainSharedModule),
    typeof(SufiValidationModule),
    typeof(AbpDddDomainSharedModule),
    typeof(SufiFeaturesModule))]
public class SufiComDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<SufiComDomainSharedModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            // Framework SufiComModule may register SufiComResource first (no DependsOn either way).
            var resource = options.Resources.ContainsResource(typeof(SufiComResource))
                ? options.Resources.Get<SufiComResource>()
                : options.Resources.Add<SufiComResource>("en");

            resource
                .AddBaseTypes(typeof(SufiChain.SufiPlatform.UI.Localization.SufiFrameworkResource))
                .AddVirtualJson("/Localization/SufiCom");
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
        {
            options.MapCodeNamespace(SufiComDomainErrorCodes.Namespace, typeof(SufiComResource));
        });
    }
}
