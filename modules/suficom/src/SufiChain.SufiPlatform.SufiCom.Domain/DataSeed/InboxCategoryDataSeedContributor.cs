using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.DataSeed;

/// <summary>
/// Seeds the standard inbox notification categories (System, Security, Workflow)
/// as tags in the <see cref="InboxNotificationConsts.TagScope"/> scope.
/// Display names are resolved via <c>InboxCategory:{slug}:DisplayName</c> localization keys
/// seeded by the Communications application localization seed contributor.
/// </summary>
public class InboxCategoryDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private static readonly string[] StandardCategories = ["System", "Security", "Workflow"];

    private readonly IInboxCategoryTagService _categoryTagService;
    private readonly ILogger<InboxCategoryDataSeedContributor> _logger;

    public InboxCategoryDataSeedContributor(
        IInboxCategoryTagService categoryTagService,
        ILogger<InboxCategoryDataSeedContributor> logger)
    {
        _categoryTagService = categoryTagService;
        _logger = logger;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        try
        {
            foreach (var category in StandardCategories)
            {
                await _categoryTagService.EnsureCategoryAsync(category);
            }
        }
        catch (Exception ex)
        {
            // Tag seeding must never break host data seeding (e.g. when tags-management is absent).
            _logger.LogWarning(ex, "Failed to seed standard inbox notification categories.");
        }
    }
}
