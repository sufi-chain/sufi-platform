using Volo.Abp.Domain;
using SufiChain.SufiPlatform.Dashboard.Localization;
using SufiChain.SufiPlatform.Validation;
using SufiChain.SufiPlatform.Validation.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.Validation;
using Volo.Abp.VirtualFileSystem;

namespace SufiChain.SufiPlatform.Dashboard;

[DependsOn(
    typeof(AbpDddDomainSharedModule),
    typeof(SufiValidationModule)
)]
public class SufiDashboardDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<SufiDashboardDomainSharedModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<SufiDashboardResource>("en")
                .AddBaseTypes(typeof(SufiValidationResource))
                .AddVirtualJson("/Localization/Dashboard");
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
        {
            options.MapCodeNamespace("Dashboard", typeof(SufiDashboardResource));
            options.MapCodeNamespace("SufiDashboard", typeof(SufiDashboardResource));
        });
    }
}
