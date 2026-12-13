using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Calendar.Events;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.ShortLinks;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.Tags.Tags;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

internal static class DashboardModuleStatsRegistration
{
    public static void AddProviders(IServiceCollection services)
    {
        Add<AiModuleStatsProvider>(services, typeof(IWorkspaceAppService), typeof(IAIAppService));
        Add<FileManagerModuleStatsProvider>(services, typeof(IFileItemAppService));
        Add<IdentityModuleStatsProvider>(services, typeof(IIdentityUserAppService));
        Add<ShortLinksModuleStatsProvider>(services, typeof(IShortUrlAppService));
        Add<CalendarModuleStatsProvider>(services, typeof(ICalendarEventAppService));
        Add<TagsModuleStatsProvider>(services, typeof(ITagAppService));
        Add<SufiComModuleStatsProvider>(services, typeof(INotificationComposerAppService));
        Add<ChatAiUsageModuleStatsProvider>(services, typeof(IChatAiUsageAppService));
        Add<FormsModuleStatsProvider>(services, typeof(IFormDefinitionAppService));
        Add<CrmModuleStatsProvider>(services, typeof(IContactAppService));
        Add<SaasModuleStatsProvider>(services, typeof(IDashboardSubscriptionInfoProvider));
        Add<AiHooshvaresModuleStatsProvider>(services, typeof(IHooshvareDefinitionAppService));
    }

    private static void Add<TProvider>(IServiceCollection services, params Type[] required)
        where TProvider : class, IModuleStatsProvider
    {
        services.AddTransient<IModuleStatsProvider>(sp =>
        {
            foreach (var serviceType in required)
            {
                if (sp.GetService(serviceType) is null)
                {
                    return AbsentModuleStatsProvider.Instance;
                }
            }

            return ActivatorUtilities.CreateInstance<TProvider>(sp);
        });
    }

    private sealed class AbsentModuleStatsProvider : IModuleStatsProvider
    {
        public static readonly AbsentModuleStatsProvider Instance = new();

        public string Module => "Absent";

        public string DisplayNameKey => "Absent";

        public string Icon => "circle";

        public string RequiredPermission => string.Empty;

        public string? RequiredFeature => null;

        public int Order => int.MaxValue;

        public Task<ModuleStatsDto?> GetStatsAsync(
            DateTime fromUtc,
            DateTime toUtc,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<ModuleStatsDto?>(null);

        public IEnumerable<StatsMetricDto> GetCatalogMetrics() => [];
    }
}
