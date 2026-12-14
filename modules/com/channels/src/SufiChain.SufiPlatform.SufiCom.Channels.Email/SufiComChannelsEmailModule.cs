using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Templates;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.TextTemplating;
using SufiChain.SufiPlatform.TextTemplating.Scriban;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;
using SufiChain.SufiPlatform.SufiCom.Channels;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

[DependsOn(
    typeof(SufiComChannelsModule),
    typeof(SufiComModule),
    typeof(SufiTextTemplatingModule),
    typeof(SufiTextTemplatingScribanModule),
    typeof(AbpBackgroundWorkersModule)
)]
public class SufiComChannelsEmailModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<SufiComChannelsEmailModule>();
        });
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<InboundEmailWorker>();
        await context.AddBackgroundWorkerAsync<TicketInboundEmailWorker>();
    }
}
