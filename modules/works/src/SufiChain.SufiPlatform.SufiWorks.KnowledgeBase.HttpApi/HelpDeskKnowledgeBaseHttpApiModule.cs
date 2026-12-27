using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RequestLocalization;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Menus;
using SufiChain.SufiPlatform.Tags;
using Volo.Abp;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

[DependsOn(
    typeof(HelpDeskKnowledgeBaseApplicationContractsModule),
    typeof(SufiMenusHttpApiModule),
    typeof(SufiTagsApplicationContractsModule),
    typeof(SufiAspNetCoreMvcModule)
)]
public class HelpDeskKnowledgeBaseHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Configure<AbpRequestLocalizationOptions>(options =>
        {
            options.RequestLocalizationOptionConfigurators.Add((_, localizationOptions) =>
            {
                localizationOptions.RequestCultureProviders.Insert(0, new KbRouteRequestCultureProvider());
                return Task.CompletedTask;
            });
        });
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        app.Use(async (http, next) =>
        {
            if (IsKnowledgeBaseArticle(http.Request.Path))
            {
                // Registered from an outer module so this callback runs after later writers and wins.
                http.Response.OnStarting(() =>
                {
                    http.Response.Headers.CacheControl = "private, no-store";
                    return Task.CompletedTask;
                });
            }

            await next(http);
        });
    }

    /// <summary><c>/kb/{project}/{language}/articles/{slug}</c>, with an optional culture prefix.</summary>
    private static bool IsKnowledgeBaseArticle(PathString path)
    {
        var segments = (path.Value ?? string.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length >= 5 &&
            segments[0].Equals("kb", StringComparison.OrdinalIgnoreCase) &&
            segments[3].Equals("articles", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return segments.Length >= 6 &&
            segments[1].Equals("kb", StringComparison.OrdinalIgnoreCase) &&
            segments[4].Equals("articles", StringComparison.OrdinalIgnoreCase);
    }
}