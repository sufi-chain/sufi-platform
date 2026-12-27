using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks;

public class HelpDeskProjectUniqueIndexTests
{
    [Fact]
    public void Project_slug_key_and_access_grant_unique_indexes_filter_soft_deleted_rows()
    {
        var builder = new ModelBuilder();
        builder.ConfigureHelpDesk();

        var project = builder.Model.FindEntityType(typeof(HelpDeskProject));
        project.ShouldNotBeNull();
        var slugIndex = project!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantId", "Slug" }));
        slugIndex.GetFilter().ShouldBe("[IsDeleted] = 0");

        var keyIndex = project.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantId", "Key" }));
        keyIndex.GetFilter().ShouldBe("[Key] IS NOT NULL AND [IsDeleted] = 0");

        var grant = builder.Model.FindEntityType(typeof(HelpDeskProjectAccessGrant));
        grant.ShouldNotBeNull();
        var grantIndex = grant!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantId", "ProjectId", "PrincipalKind", "PrincipalId" }));
        grantIndex.GetFilter().ShouldBe("[IsDeleted] = 0");
    }
}
