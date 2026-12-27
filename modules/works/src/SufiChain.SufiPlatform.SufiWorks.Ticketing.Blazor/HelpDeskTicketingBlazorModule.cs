using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.FileManager.Blazor.Public;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Menus;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Services;
using SufiChain.SufiPlatform.Calendar.Blazor.Public;
using SufiChain.SufiPlatform.Identity.Blazor.Public;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing;

[DependsOn(
    typeof(HelpDeskTicketingApplicationContractsModule),
    typeof(SufiFileManagerBlazorPublicModule),
    typeof(SufiCalendarBlazorPublicModule),
    typeof(SufiIdentityBlazorPublicModule),
    typeof(SufiComChatBlazorPublicModule)
)]
public class HelpDeskTicketingBlazorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<IProjectSettingsTabContributor, TicketingProjectSettingsTabContributor>();
        context.Services.AddScoped<TicketingComposerJsInterop>();
        context.Services.AddScoped<HelpDeskEmbeddedChrome>();
        context.Services.AddScoped<HelpDeskBudgetToolbarState>();

        Configure<SufiNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new TicketingMenuContributor());
        });

        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(HelpDeskTicketingBlazorModule).Assembly);
        });
    }
}