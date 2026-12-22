using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsPageUniqueIndexTests
{
    [Fact]
    public void Page_slug_unique_index_filters_soft_deleted_rows()
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiCMS();
        var entity = builder.Model.FindEntityType(typeof(Page));
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantId", "Kind", "Slug" }));
        index.GetFilter().ShouldBe("[IsDeleted] = 0");
    }
}
