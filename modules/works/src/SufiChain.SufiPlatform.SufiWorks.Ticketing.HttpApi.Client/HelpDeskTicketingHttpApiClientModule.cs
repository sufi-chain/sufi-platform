using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Core;
using Volo.Abp.Modularity;

using Volo.Abp.Http.Client;
namespace SufiChain.SufiPlatform.SufiWorks.Ticketing;

[DependsOn(
    typeof(HelpDeskTicketingApplicationContractsModule),
    typeof(AbpHttpClientModule)
)]
public class HelpDeskTicketingHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(HelpDeskTicketingApplicationContractsModule).Assembly,
            TicketingConsts.ModuleName);
    }
}
