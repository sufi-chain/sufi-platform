using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Core;
using SufiChain.SufiPlatform.Menus;
using Volo.Abp.Modularity;

using Volo.Abp.Http.Client;
namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

[DependsOn(
    typeof(HelpDeskKnowledgeBaseApplicationContractsModule),
    typeof(AbpHttpClientModule),
    typeof(SufiMenusHttpApiClientModule))]
public class HelpDeskKnowledgeBaseHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(HelpDeskKnowledgeBaseApplicationContractsModule).Assembly,
            KnowledgeBaseConsts.ModuleName);
    }
}