using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.HelpDesk.Data;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.HelpDesk.Storage;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Data;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk;

[DependsOn(
    typeof(HelpDeskApplicationContractsModule),
    typeof(HelpDeskDomainModule),
    typeof(SufiComChatApplicationModule),
    typeof(SufiAIHooshvareApplicationModule),
    typeof(SufiAIHooshvareApplicationContractsModule),
    typeof(SufiAIAbstractionsModule),
    typeof(SufiDddApplicationModule),
    typeof(SufiFileManagerApplicationModule)
)]
public class HelpDeskApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<IKBStoragePolicyChecker, KBStoragePolicyChecker>();

        Configure<FileManagerOptions>(HelpDeskAttachmentStructureDefinition.Apply);
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        // HelpDesk.Application registers before LiveChat/Ticketing/KB Application modules, so this
        // contributor would otherwise run before those *HooshvareDataSeedContributor types insert
        // VisitorSupport / AgentReply / ArticleEditor. Move it to the end of the seed list.
        context.Services.PostConfigure<AbpDataSeedOptions>(options =>
        {
            var assignmentSeed = typeof(HelpDeskProjectAiWorkspaceAssignmentDataSeedContributor);
            if (options.Contributors.Remove(assignmentSeed))
            {
                options.Contributors.Add(assignmentSeed);
            }

            var attachmentSeed = typeof(HelpDeskAttachmentFolderDataSeedContributor);
            if (options.Contributors.Remove(attachmentSeed))
            {
                options.Contributors.Add(attachmentSeed);
            }
        });
    }
}
