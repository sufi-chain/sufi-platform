using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using Volo.Abp.UI.Navigation.Urls;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.Tags;
using SufiChain.SufiPlatform.FileManager.Configuration;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.Users;
using Volo.Abp;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;
using Volo.Abp.Mapperly;
using Volo.Abp.Caching;

namespace SufiChain.SufiPlatform.SufiCMS;

[DependsOn(
    typeof(SufiCMSDomainModule),
    typeof(SufiCMSApplicationContractsModule),
    typeof(SufiTagsApplicationModule),
    typeof(AbpCachingModule),
    typeof(AbpMapperlyModule),
    typeof(AbpBackgroundJobsAbstractionsModule),
    typeof(AbpBackgroundWorkersModule),
    typeof(SufiChain.SufiPlatform.EventBus.SufiEventBusAbstractionsModule),
    typeof(SufiUsersAbstractionModule),
    typeof(SufiAIHooshvareApplicationModule))]
public class SufiCMSApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        context.Services.Configure<CmsPublicHostOptions>(configuration.GetSection(CmsPublicHostOptions.SectionName));
        Configure<AppUrlOptions>(options =>
        {
            var configured = CmsPublicMediaUrl.ConfiguredPublicRoot(
                configuration["App:PublicHostUrl"],
                configuration["OpenIddict:Applications:SufiPlatform_PublicHost:RootUrl"]);
            if (!string.IsNullOrWhiteSpace(configured))
            {
                options.Applications[CmsPublicMediaUrl.PublicAppName].RootUrl = configured;
                return;
            }

            var current = options.Applications[CmsPublicMediaUrl.PublicAppName].RootUrl;
            if (!string.IsNullOrWhiteSpace(current))
            {
                return;
            }

            var configuredScheme = configuration[$"{CmsPublicHostOptions.SectionName}:Scheme"];
            var configuredDomain = configuration[$"{CmsPublicHostOptions.SectionName}:BaseDomain"];
            var scheme = string.Equals(configuredScheme, "http", StringComparison.OrdinalIgnoreCase) ? "http" : "https";
            var domain = string.IsNullOrWhiteSpace(configuredDomain) ? "sufichain.com" : configuredDomain.Trim().Trim('.');
            options.Applications[CmsPublicMediaUrl.PublicAppName].RootUrl = $"{scheme}://{{{{tenantName}}}}.{domain}";
        });
        context.Services.AddTransient<ICmsDnsTxtLookup, CmsDnsTxtLookup>();
        context.Services.Replace(ServiceDescriptor.Transient<IAgentPublishApprovalSink, CmsAgentPublishApprovalSink>());
        context.Services.AddMapperlyObjectMapper<SufiCMSApplicationModule>();

        // sufi-chain#479: the cms-media structure's names are seeded under the SufiCMS resource. Unregistered, the
        // File Manager looked them up in SufiFileManager and showed the stored English "Website media" in fa.
        FileStructureLocalizationRegistry.Register(CMSConsts.MediaStructureKey, CmsMediaStructureSeedContributor.ResourceName);
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<CmsScheduledPublishWorker>();
    }
}
