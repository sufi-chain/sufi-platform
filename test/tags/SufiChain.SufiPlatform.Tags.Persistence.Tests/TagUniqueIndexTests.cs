using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.Tags.EntityFrameworkCore;
using SufiChain.SufiPlatform.Tags.Tags;
using Xunit;

namespace SufiChain.SufiPlatform.Tags;

public class TagUniqueIndexTests
{
    [Fact]
    public void Tag_name_unique_index_filters_soft_deleted_rows()
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiTags();
        var entity = builder.Model.FindEntityType(typeof(Tag));
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantId", "Scope", "NormalizedName" }));
        index.GetFilter().ShouldBe("[IsDeleted] = 0");
    }

    [Fact]
    public void Tag_link_unique_index_includes_host_rows()
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiTags();
        var entity = builder.Model.FindEntityType(typeof(TagLink));
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantId", "EntityType", "EntityId", "TagId" }));
        index.GetFilter().ShouldBeNull();
    }
}
