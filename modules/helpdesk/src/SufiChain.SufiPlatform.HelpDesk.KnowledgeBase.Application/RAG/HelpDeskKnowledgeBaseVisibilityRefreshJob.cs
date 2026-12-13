using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.RAG;

public class HelpDeskKnowledgeBaseVisibilityRefreshJob :
    AsyncBackgroundJob<HelpDeskKnowledgeBaseVisibilityRefreshJobArgs>,
    ITransientDependency
{
    public const int MaxAttempts = 3;

    private readonly HelpDeskKnowledgeBaseVisibilityRefresher _refresher;
    private readonly IBackgroundJobManager _backgroundJobManager;
    private readonly ICurrentTenant _currentTenant;

    public HelpDeskKnowledgeBaseVisibilityRefreshJob(
        HelpDeskKnowledgeBaseVisibilityRefresher refresher,
        IBackgroundJobManager backgroundJobManager,
        ICurrentTenant currentTenant)
    {
        _refresher = refresher;
        _backgroundJobManager = backgroundJobManager;
        _currentTenant = currentTenant;
    }

    public static TimeSpan RetryDelay(int failedAttempt)
    {
        var attempt = failedAttempt < 1 ? 1 : failedAttempt;
        return TimeSpan.FromMinutes(Math.Pow(2, attempt - 1));
    }

    public override async Task ExecuteAsync(HelpDeskKnowledgeBaseVisibilityRefreshJobArgs args)
    {
        var attempt = args.Attempt < 1 ? 1 : args.Attempt;
        using (_currentTenant.Change(args.TenantId))
        {
            try
            {
                await _refresher.RefreshAsync(args.ProjectId);
            }
            catch (Exception exception)
            {
                if (attempt >= MaxAttempts)
                {
                    Logger.LogError(
                        exception,
                        "Knowledge base public-switch reindex failed for project {ProjectId} after {Attempt} attempts.",
                        args.ProjectId,
                        attempt);
                    return;
                }

                Logger.LogWarning(
                    exception,
                    "Knowledge base public-switch reindex failed for project {ProjectId} on attempt {Attempt}. Queued again.",
                    args.ProjectId,
                    attempt);
                await _backgroundJobManager.EnqueueAsync(
                    new HelpDeskKnowledgeBaseVisibilityRefreshJobArgs
                    {
                        ProjectId = args.ProjectId,
                        TenantId = args.TenantId,
                        Attempt = attempt + 1
                    },
                    delay: RetryDelay(attempt));
            }
        }
    }
}
