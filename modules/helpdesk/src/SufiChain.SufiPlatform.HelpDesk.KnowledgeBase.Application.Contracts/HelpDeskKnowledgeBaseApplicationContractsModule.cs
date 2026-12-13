using SufiChain.SufiPlatform.Content.Rendering;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.Tags;
using SufiChain.SufiPlatform.Authorization;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

[DependsOn(
    typeof(HelpDeskKnowledgeBaseDomainSharedModule),
    typeof(HelpDeskApplicationContractsModule),
    typeof(SufiTagsApplicationContractsModule),
    typeof(SufiDddApplicationContractsModule),
    typeof(SufiAuthorizationModule),
    typeof(ContentRenderingModule)
)]
public class HelpDeskKnowledgeBaseApplicationContractsModule : AbpModule
{
}