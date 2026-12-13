using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Localization;
using SufiChain.SufiPlatform.UI;
using SufiChain.SufiPlatform.UI.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

[DependsOn(typeof(SufiUiDomainSharedModule))]
public class SufiComChatBotDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<SufiComChatBotDomainSharedModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<ChatBotResource>("en")
                .AddBaseTypes(typeof(SufiFrameworkResource))
                .AddVirtualJson("/Localization/ChatBot");
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
        {
            options.MapCodeNamespace("ChatBot", typeof(ChatBotResource));
        });
    }
}
