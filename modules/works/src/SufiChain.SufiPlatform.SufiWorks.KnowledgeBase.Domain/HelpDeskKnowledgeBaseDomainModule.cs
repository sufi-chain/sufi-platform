using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Services;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.Menus;
using Volo.Abp.Modularity;
using Volo.Abp.Domain;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

[DependsOn(
    typeof(HelpDeskKnowledgeBaseDomainSharedModule),
    typeof(HelpDeskDomainModule),
    typeof(AbpDddDomainModule),
    typeof(SufiAIAbstractionsModule),
    typeof(SufiMenusDomainModule),
    typeof(SufiChain.SufiPlatform.EventBus.SufiEventBusAbstractionsModule)
)]
public class HelpDeskKnowledgeBaseDomainModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<KBStorageOptions>(options =>
        {
            // Hosts can override LocalStoragePath and Git settings; per-project storage type is authoritative.
        });

        context.Services.AddTransient<DatabaseOnlyStorageProvider>();
        context.Services.AddTransient<LocalOnlyStorageProvider>();
        context.Services.AddTransient<GitBackedStorageProvider>();
        context.Services.AddTransient<IKBStorageProviderResolver, KBStorageProviderResolver>();
        context.Services.AddTransient<IKnowledgeBasePublicationGuard, AllowKnowledgeBasePublicationGuard>();
    }
}