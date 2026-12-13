using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.Localization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Localization;
using SufiChain.SufiPlatform.Validation;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

using Volo.Abp.Domain;
using SufiChain.SufiPlatform.UI;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

[DependsOn(
    typeof(HelpDeskDomainSharedModule),
    typeof(SufiUiDomainSharedModule),
    typeof(SufiValidationModule),
    typeof(AbpDddDomainSharedModule)
)]
public class HelpDeskTicketingDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<HelpDeskTicketingDomainSharedModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<TicketingResource>("en")
                .AddBaseTypes(typeof(HelpDeskResource), typeof(SufiChain.SufiPlatform.UI.Localization.SufiUiResource))
                .AddVirtualJson("/Localization/Ticketing");
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
        {
            options.MapCodeNamespace(TicketingErrorCodes.Namespace, typeof(TicketingResource));
        });
    }
}
