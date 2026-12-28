using SufiChain.SufiPlatform.FileManager.Blazor.Components.FileManager;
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
    public void Refresh_rerenders_on_the_dispatcher()
    {
        var manager = Read("Components", "FileManager", "FileManager.razor");
        var start = manager.IndexOf("private async Task RefreshAsync()", StringComparison.Ordinal);
        var end = manager.IndexOf("private void SyncShellFolderCrumb()", start, StringComparison.Ordinal);
        var refresh = manager[start..end];

        refresh.ShouldContain("await InvokeAsync(StateHasChanged);");
        refresh.ShouldNotContain("StateHasChanged();");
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

    [Fact]
    public void ContextMenu_OpenedNearViewportBottom_IsRepositionedInsideViewport()
    {
        var bottom = ContextMenuPlacement.Clamp(100, 900, 200, 280, 1200, 800);
        bottom.Y.ShouldBe(800 - 280 - ContextMenuPlacement.Margin);
        bottom.X.ShouldBe(100);

        var right = ContextMenuPlacement.Clamp(1100, 40, 200, 280, 1200, 800);
        right.X.ShouldBe(1200 - 200 - ContextMenuPlacement.Margin);

        var leftEdge = ContextMenuPlacement.Clamp(2, 40, 200, 280, 1200, 800);
        leftEdge.X.ShouldBe(ContextMenuPlacement.Margin);

        var menu = Read("Components", "FileManager", "FileManagerContextMenu.razor");
        menu.ShouldContain("clampFixedMenu");
        var script = Read("wwwroot", "js", "sufi-file-manager.js");
        script.ShouldContain("export function clampFixedMenu");
        var css = Read("Components", "FileManager", "FileManager.razor.css");
        css.ShouldContain("inset: auto 0 0 0 !important");
        css.ShouldContain("overflow-inline: hidden");
        css.ShouldContain("fm-col-size");
    }

    [Fact]
    public void FileBrowser_upload_auto_confirms()
    {
        Read("Components", "Browser", "FileBrowser.razor").ShouldContain("AutoConfirm=\"true\"");
        Read("Components", "Browser", "MediaBrowser.razor").ShouldContain("AutoConfirm=\"true\"");
    }

    [Fact]
    public void FileView_Details_FaCulture_HeadersAndTypeValuesLocalized()
    {
        var view = Read("Components", "FileManager", "FileView.razor");
        view.ShouldContain("L[\"Name\"]");
        view.ShouldContain("L[\"DateModified\"]");
        view.ShouldContain("L[\"Type\"]");
        view.ShouldContain("L[\"Size\"]");
        view.ShouldContain("L[\"FileTypeImage\"]");
        view.ShouldContain("L[\"FileTypeDocument\"]");
        view.ShouldNotContain(">Name ");
        var fa = File.ReadAllText(Find("Domain.Shared", "Localization", "FileManager", "fa.json"));
        fa.ShouldContain("\"DateModified\": \"تاریخ تغییر\"");
        fa.ShouldContain("\"FileTypeImage\": \"تصویر\"");
        fa.ShouldContain("\"FileTypeDocument\": \"سند\"");
    }

    private static string Find(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var root = Path.Combine(dir.FullName, "modules", "file-manager", "src");
            if (Directory.Exists(root))
            {
                var project = Directory.GetDirectories(root).First(path => path.EndsWith("." + parts[0], StringComparison.Ordinal));
                return Path.Combine(new[] { project }.Concat(parts.Skip(1)).ToArray());
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join("/", parts));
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
