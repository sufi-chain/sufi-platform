using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Localization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Localization;
using SufiChain.SufiPlatform.Validation;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

using Volo.Abp.Domain;
using SufiChain.SufiPlatform.UI;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

[DependsOn(
    typeof(HelpDeskDomainSharedModule),
    typeof(SufiUiDomainSharedModule),
    typeof(SufiValidationModule),
    typeof(AbpDddDomainSharedModule)
)]
public class HelpDeskLiveChatDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<HelpDeskLiveChatDomainSharedModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<LiveChatResource>("en")
                .AddBaseTypes(typeof(HelpDeskResource), typeof(SufiChain.SufiPlatform.UI.Localization.SufiUiResource))
                .AddVirtualJson("/Localization/LiveChat");
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
        {
            options.MapCodeNamespace(LiveChatErrorCodes.Namespace, typeof(LiveChatResource));
        });
    }
}
