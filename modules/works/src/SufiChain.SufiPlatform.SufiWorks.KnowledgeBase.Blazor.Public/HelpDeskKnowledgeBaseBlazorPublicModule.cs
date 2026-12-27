using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.UI.Bundling;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

[DependsOn(typeof(HelpDeskKnowledgeBaseApplicationContractsModule))]
public class HelpDeskKnowledgeBaseBlazorPublicModule : AbpModule
{
    private const string GlobalStyleBundleName = "Blazor.SufiTheme.SufiBlazor.Global";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        KnowledgeBaseLayouts.Public = typeof(Layouts.KnowledgeBasePublicLayout);

        var raw = context.Services.GetConfiguration()["KnowledgeBase:PublicDisplay:HideAiContextSection"];
        var hideAiContext = !string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(raw, "0", StringComparison.OrdinalIgnoreCase);
        context.Services.AddSingleton(new KnowledgeBasePublicDisplayOptions
        {
            HideAiContextSection = hideAiContext
        });

        Configure<BundleOptions>(options =>
        {
            options.StyleBundles.Add(
                GlobalStyleBundleName,
                "/_content/SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Blazor.Public/knowledge-base-public.css");
        });

        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Add(typeof(HelpDeskKnowledgeBaseBlazorPublicModule).Assembly);
        });
    }
}
