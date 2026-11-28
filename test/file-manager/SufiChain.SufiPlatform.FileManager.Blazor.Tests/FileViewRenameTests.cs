using System.Reflection;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager.Blazor.Components.FileManager;
using SufiChain.SufiPlatform.FileManager.Blazor.Public.Services;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.FileManager.Localization;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Tests;

/// <summary>FM-16 / FM-12. F2 renames one item, and Details can scroll to Type and Size.</summary>
public class FileViewRenameTests : BunitContext
{
    public FileViewRenameTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiFileManagerResource>>(new KeyLocalizer<SufiFileManagerResource>());
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton(Substitute.For<IConfiguration>());
        Services.AddSingleton(Substitute.For<IFileItemUrlProvider>());
    }

    [Fact]
    public void F2_OneSelectedFile_ShowsRenameBox()
    {
        var fileId = Guid.NewGuid();
        var state = OneFile(fileId);
        var cut = Render<FileView>(p => p.Add(x => x.State, state));
        WireStart(cut, state);

        cut.Find(".fm-file-view").KeyDown("F2");
        cut.Render();

        state.IsRenaming.ShouldBeTrue();
        state.RenamingItemId.ShouldBe(fileId);
        cut.Markup.ShouldContain("fm-rename-input");
    }

    [Fact]
    public void F2_WhileTypingInSearch_DoesNothing()
    {
        var fileId = Guid.NewGuid();
        var state = OneFile(fileId);
        var started = 0;
        var cut = Render<SearchHost>(p => p.Add(x => x.State, state));
        WireStart(cut.FindComponent<FileView>(), state, () => started++);

        cut.Find("#fm-search").KeyDown("F2");

        started.ShouldBe(0);
        state.IsRenaming.ShouldBeFalse();
        var toolbar = Read("Components", "FileManager", "FileManagerToolbar.razor");
        toolbar.ShouldContain("fm-toolbar-search\" @onkeydown:stopPropagation=\"true\"");
    }

    [Fact]
    public void F2_TwoSelected_DoesNothing()
    {
        var state = OneFile(Guid.NewGuid());
        state.SelectedFiles.Add(Guid.NewGuid());
        var started = 0;
        var cut = Render<FileView>(p => p.Add(x => x.State, state));
        WireStart(cut, state, () => started++);

        cut.Find(".fm-file-view").KeyDown(F2());

        started.ShouldBe(0);
        state.IsRenaming.ShouldBeFalse();
    }

    [Fact]
    public void DetailsTable_SitsInsideHorizontalScroll()
    {
        var razor = Read("Components", "FileManager", "FileView.razor");
        var details = razor.Split("case FileViewMode.Details:", 2)[1].Split("break;", 2)[0];
        var scroll = details.IndexOf("fm-details-scroll", StringComparison.Ordinal);
        var table = details.IndexOf("fm-details-table", StringComparison.Ordinal);

        scroll.ShouldBeGreaterThanOrEqualTo(0);
        table.ShouldBeGreaterThan(scroll);
        details.Split("fm-details-scroll").Length.ShouldBe(2);

        var css = Read("Components", "FileManager", "FileManager.razor.css");
        css.ShouldContain("fm-details-scroll");
        css.ShouldContain("overflow-inline: auto");
    }

    private static void WireStart(IRenderedComponent<FileView> cut, FileManagerState state, Action? started = null)
    {
        var property = typeof(FileView).GetProperty("OnStartRename");
        property.ShouldNotBeNull();
        var callback = EventCallback.Factory.Create(cut.Instance, () =>
        {
            started?.Invoke();
            state.IsRenaming = true;
            state.RenamingItemId = state.SelectedFiles.FirstOrDefault() != default
                ? state.SelectedFiles.First()
                : state.SelectedFolders.FirstOrDefault();
        });
        property!.SetValue(cut.Instance, callback);
    }

    private static FileManagerState OneFile(Guid fileId)
    {
        var state = new FileManagerState
        {
            ViewMode = FileViewMode.LargeIcons,
            SourceMode = FileExplorerSourceMode.DirectoryMap,
            Contents = new FolderContentsDto
            {
                Files = { new FileItemDto { Id = fileId, Name = "notes.txt", OriginalName = "notes.txt", FileType = FileType.Document, MimeType = "text/plain" } }
            }
        };
        state.SelectedFiles.Add(fileId);
        return state;
    }

    private static KeyboardEventArgs F2() => new() { Key = "F2" };

    private sealed class SearchHost : ComponentBase
    {
        [Parameter] public FileManagerState State { get; set; } = new();

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "fm-toolbar-search");
            builder.AddEventStopPropagationAttribute(2, "onkeydown", true);
            builder.OpenElement(3, "input");
            builder.AddAttribute(4, "id", "fm-search");
            builder.AddAttribute(5, "onkeydown", EventCallback.Factory.Create<KeyboardEventArgs>(this, () => { }));
            builder.AddEventStopPropagationAttribute(6, "onkeydown", true);
            builder.CloseElement();
            builder.CloseElement();
            builder.OpenComponent<FileView>(5);
            builder.AddAttribute(6, "State", State);
            builder.CloseComponent();
        }
    }

    private static string Read(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(new[] { dir.FullName, "modules", "file-manager", "src", "SufiChain.SufiPlatform.FileManager.Blazor" }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join("/", parts));
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new KeyLocalizer<SufiFileManagerResource>();
        public IStringLocalizer Create(string baseName, string location) => new KeyLocalizer<SufiFileManagerResource>();
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
