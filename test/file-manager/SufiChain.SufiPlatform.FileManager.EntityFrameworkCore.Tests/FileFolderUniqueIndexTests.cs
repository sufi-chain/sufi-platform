using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.FileManager.EntityFrameworkCore;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager;

public class FileFolderUniqueIndexTests
{
    [Fact]
    public void Folder_path_unique_index_filters_soft_deleted_rows()
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiFileManager();
        var entity = builder.Model.FindEntityType(typeof(FileFolder));
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "TenantId", "Path" }));
        index.GetFilter().ShouldBe("[IsDeleted] = 0");
    }
}
