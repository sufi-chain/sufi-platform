using Shouldly;
using SufiChain.SufiPlatform.FileManager.Blazor.Components.FileManager;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Tests;

public class FileItemPresentationTests
{
    [Fact]
    public void A_text_file_keeps_its_extension_and_the_menu_file_is_the_download()
    {
        FileItemPresentation.DisplayName("notes", "notes.txt").ShouldBe("notes.txt");
        FileItemPresentation.DisplayName("notes.txt", "notes.txt").ShouldBe("notes.txt");
        FileItemPresentation.DisplayName(null, "notes.txt").ShouldBe("notes.txt");
        FileItemPresentation.DisplayName("photo", "photo.png").ShouldBe("photo.png");

        var fileId = Guid.NewGuid();
        FileItemPresentation.DownloadFileId(fileId, 0, Guid.Empty).ShouldBe(fileId);
        FileItemPresentation.DownloadFileId(null, 3, fileId).ShouldBeNull();
    }
}
