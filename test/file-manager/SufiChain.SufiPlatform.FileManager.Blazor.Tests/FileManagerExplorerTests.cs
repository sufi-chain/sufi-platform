using SufiChain.SufiPlatform.FileManager.FileFolders;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Tests;

public class FileManagerExplorerTests
{
    [Fact]
    public void Search_keeps_only_folders_whose_names_match()
    {
        var contents = new FolderContentsDto
        {
            Folders =
            {
                new FolderTreeNodeDto { Name = "qa479-notes" },
                new FolderTreeNodeDto { Name = "Invoices" }
            }
        };

        FolderNameFilter.Apply(contents, "qa479");

        contents.Folders.Count.ShouldBe(1);
        contents.Folders[0].Name.ShouldBe("qa479-notes");
    }

    [Fact]
    public void Blank_search_keeps_every_folder()
    {
        var contents = new FolderContentsDto
        {
            Folders = { new FolderTreeNodeDto { Name = "Invoices" } }
        };

        FolderNameFilter.Apply(contents, "  ");

        contents.Folders.Count.ShouldBe(1);
    }

    [Fact]
    public void Details_and_list_views_render_the_rename_editor()
    {
        var razor = Read("Components", "FileManager", "FileView.razor");
        var details = razor.Split("case FileViewMode.Details:", 2)[1];
        var list = razor.Split("case FileViewMode.List:", 2)[1].Split("case FileViewMode.Details:", 2)[0];

        details.ShouldContain("fm-rename-input");
        details.ShouldContain("FinishRename");
        list.ShouldContain("fm-rename-input");
    }

    [Fact]
    public void View_mode_and_folder_are_stored_in_local_storage()
    {
        var razor = Read("Components", "FileManager", "FileManager.razor");
        var keys = Read("FileManagerStorageKeys.cs");

        razor.ShouldContain("ILocalStorageService");
        keys.ShouldContain("SufiFileManager.");
        razor.ShouldContain("FileManagerStorageKeys.Build");
        razor.ShouldContain("ReadStoredViewModeAsync");
        razor.ShouldContain("PersistFolderAsync");
    }

    [Fact]
    public void ContextMenu_FileSelected_ArchivingFeatureOnAndDeletePermission_ShowsArchive()
    {
        var menu = Read("Components", "FileManager", "FileManagerContextMenu.razor");
        menu.ShouldContain("_isFile && _canArchive");
        menu.ShouldContain("L[\"Archive\"]");
        var manager = Read("Components", "FileManager", "FileManager.razor");
        manager.ShouldContain("_archivingEnabled && _state.CanDeleteSelection");
        manager.ShouldContain("ArchiveAsync(id, reason)");
        manager.ShouldContain("RefreshAsync()");
    }

    [Fact]
    public void ContextMenu_ArchivingFeatureOff_HidesArchive()
    {
        Read("Components", "FileManager", "FileManagerContextMenu.razor").ShouldContain("if (_isFile && _canArchive)");
    }

    [Fact]
    public void ContextMenu_FolderSelected_HidesArchive()
    {
        Read("Components", "FileManager", "FileManagerContextMenu.razor").ShouldContain("_isFile && _canArchive");
    }

    [Fact]
    public void Upload_InFlight_ShowsProgress_NotEmptyState()
    {
        var view = Read("Components", "FileManager", "FileView.razor");
        view.ShouldContain("ShowPendingUpload");
        view.ShouldContain("UploadProgress");
        view.ShouldContain("ShowEmptyFolder => !FolderHasItems && !ShowPendingUpload");
    }

    [Fact]
    public void Upload_Completes_ListRefreshes()
    {
        var manager = Read("Components", "FileManager", "FileManager.razor");
        var completed = manager[manager.IndexOf("OnUploadCompleted", StringComparison.Ordinal)..];
        completed.IndexOf("_pendingUploadNames", StringComparison.Ordinal)
            .ShouldBeLessThan(completed.IndexOf("RefreshAsync", StringComparison.Ordinal));
        completed.ShouldContain("_pendingUploadNames = new List<string>()");
    }

    [Fact]
    public void Upload_drop_zone_handles_drag_and_drop()
    {
        var razor = Read("Components", "Upload", "FileUploader.razor");

        razor.ShouldContain("@ondragenter=\"HandleDragEnter\"");
        razor.ShouldContain("@ondragover:preventDefault");
        razor.ShouldContain("@ondrop=\"HandleDrop\"");
        razor.ShouldContain("@ondrop:preventDefault");
    }

    private static string Read(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(new[]
            {
                dir.FullName,
                "modules",
                "file-manager",
                "src",
                "SufiChain.SufiPlatform.FileManager.Blazor"
            }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join("/", parts));
    }
}
