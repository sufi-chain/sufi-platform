using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCMS.Site;
using SufiChain.SufiPlatform.SufiCMS.Webhooks;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;

[ConnectionStringName(SufiCMSDbProperties.ConnectionStringName)]
public class CMSDbContext : AbpDbContext<CMSDbContext>, ICMSDbContext
{
    public DbSet<Page> Pages { get; set; } = null!;
    public DbSet<PageVariant> PageVariants { get; set; } = null!;
    public DbSet<PageRevision> PageRevisions { get; set; } = null!;
    public DbSet<CmsPreviewShareToken> CmsPreviewShareTokens { get; set; } = null!;
    public DbSet<SiteSettings> SiteSettings { get; set; } = null!;
    public DbSet<CmsPendingAction> CmsPendingActions { get; set; } = null!;
    public DbSet<CmsMediaUsage> CmsMediaUsages { get; set; } = null!;
    public DbSet<CmsWebhookSubscription> CmsWebhookSubscriptions { get; set; } = null!;
    public DbSet<CmsWebhookDelivery> CmsWebhookDeliveries { get; set; } = null!;
    public DbSet<RedirectRule> RedirectRules { get; set; } = null!;
    public DbSet<RobotsTxt> RobotsTxts { get; set; } = null!;
    public DbSet<AnalyticsEvent> AnalyticsEvents { get; set; } = null!;
    public DbSet<CommentThread> CommentThreads { get; set; } = null!;
    public DbSet<Comment> Comments { get; set; } = null!;
    public DbSet<Reaction> Reactions { get; set; } = null!;
    public DbSet<Rating> Ratings { get; set; } = null!;
    public DbSet<CmsCustomDomain> CustomDomains { get; set; } = null!;

    public CMSDbContext(DbContextOptions<CMSDbContext> options) : base(options)
    {
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        try
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch (AbpDbConcurrencyException)
        {
            AbandonPendingChanges();
            throw;
        }
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (AbpDbConcurrencyException)
        {
            AbandonPendingChanges();
            throw;
        }
    }

    /// <summary>
    /// A failed optimistic update leaves the page Modified. The outer unit of work would save it again and fail the turn.
    /// Drop those unsaved CMS entries so the rest of the turn can commit.
    /// </summary>
    private void AbandonPendingChanges()
    {
        foreach (EntityEntry entry in ChangeTracker.Entries().ToList())
        {
            if (entry.State is EntityState.Unchanged or EntityState.Detached)
            {
                continue;
            }

            entry.State = EntityState.Detached;
        }
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureSufiCMS();
    }
}
