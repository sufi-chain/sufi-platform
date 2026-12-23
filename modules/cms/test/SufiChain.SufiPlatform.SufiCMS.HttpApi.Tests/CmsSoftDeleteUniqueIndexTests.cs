using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsSoftDeleteUniqueIndexTests
{
    [Fact]
    public void Redirect_from_path_unique_index_filters_soft_deleted_rows()
    {
        AssertUniqueFilter(typeof(RedirectRule), new[] { "TenantId", "FromPath" }, "[IsDeleted] = 0");
    }

    [Fact]
    public void Comment_thread_target_unique_index_filters_soft_deleted_rows()
    {
        AssertUniqueFilter(typeof(CommentThread), new[] { "TenantId", "TargetType", "TargetId" }, "[IsDeleted] = 0");
    }

    [Fact]
    public void Reaction_kind_unique_index_filters_soft_deleted_rows()
    {
        AssertUniqueFilter(typeof(Reaction), new[] { "TenantId", "PageId", "Kind" }, "[IsDeleted] = 0");
    }

    [Fact]
    public void Rating_identity_unique_index_filters_soft_deleted_rows()
    {
        AssertUniqueFilter(typeof(Rating), new[] { "TenantId", "PageId", "UserId", "SessionKey" }, "[IsDeleted] = 0");
    }

    [Fact]
    public void Site_settings_tenant_unique_index_filters_soft_deleted_rows()
    {
        AssertUniqueFilter(typeof(SiteSettings), new[] { "TenantId" }, "[IsDeleted] = 0");
    }

    private static void AssertUniqueFilter(Type entityType, string[] properties, string filter)
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiCMS();
        var entity = builder.Model.FindEntityType(entityType);
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name).SequenceEqual(properties));
        index.GetFilter().ShouldBe(filter);
    }
}
