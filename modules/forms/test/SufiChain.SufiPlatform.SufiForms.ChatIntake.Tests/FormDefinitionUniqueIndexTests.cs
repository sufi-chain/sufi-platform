using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiForms.Forms;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormDefinitionUniqueIndexTests
{
    [Fact]
    public void Form_key_unique_index_filters_soft_deleted_rows()
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiForms();
        var entity = builder.Model.FindEntityType(typeof(FormDefinition));
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantId", "Key" }));
        index.GetFilter().ShouldBe("[IsDeleted] = 0");
    }
}
