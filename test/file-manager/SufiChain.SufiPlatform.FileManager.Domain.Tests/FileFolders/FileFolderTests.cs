using System;
using Shouldly;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.FileFolders;

public class FileFolderTests
{
    [Fact]
    public void ConvertToStructureRoot_clears_parent_and_binds_the_structure_key()
    {
        var folder = new FileFolder(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "legacy",
            "/legacy",
            FolderType.Custom,
            Guid.NewGuid());

        folder.ConvertToStructureRoot("General", "general");

        folder.Type.ShouldBe(FolderType.Structure);
        folder.Name.ShouldBe("General");
        folder.StructureKey.ShouldBe("general");
        folder.ParentId.ShouldBeNull();
        folder.Path.ShouldBe("/legacy");
    }

    [Fact]
    public void SetPath_and_SetStructureKey_update_descendant_state()
    {
        var folder = new FileFolder(
            Guid.NewGuid(),
            null,
            "child",
            "/old/child",
            FolderType.Custom,
            Guid.NewGuid());

        folder.SetPath("/new/child");
        folder.SetStructureKey("HelpDeskAttachments");
        folder.MarkAsCustom();

        folder.Path.ShouldBe("/new/child");
        folder.StructureKey.ShouldBe("HelpDeskAttachments");
        folder.Type.ShouldBe(FolderType.Custom);
    }
}
