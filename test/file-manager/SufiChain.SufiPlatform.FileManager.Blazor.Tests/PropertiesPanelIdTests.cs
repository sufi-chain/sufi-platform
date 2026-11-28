using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.FileManager.Blazor.Components.FileManager;
using SufiChain.SufiPlatform.FileManager.Blazor.Public.Services;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.FileManager.FileTypes;
using SufiChain.SufiPlatform.FileManager.Localization;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Tests;

/// <summary>SEC-13 setup. Properties shows one item id and a copy button.</summary>
public class PropertiesPanelIdTests : BunitContext
{
    public PropertiesPanelIdTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiFileManagerResource>>(new KeyLocalizer<SufiFileManagerResource>());
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton(Substitute.For<IConfiguration>());
        Services.AddSingleton(Substitute.For<IFileItemUrlProvider>());
        var zones = Substitute.For<IUserTimeZoneDisplay>();
        zones.GetAsync().Returns(TimeZoneInfo.Utc);
        Services.AddSingleton(zones);
    }

    [Fact]
    public void PropertiesPanel_SingleFile_ShowsIdAndCopyButton()
    {
        var id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var cut = Render<PropertiesPanel>(p => p.Add(x => x.SelectedFiles, new List<FileItemDto>
        {
            new()
            {
                Id = id,
                Name = "notes.txt",
                OriginalName = "notes.txt",
                FileType = FileType.Document,
                MimeType = "text/plain"
            }
        }));

        cut.Markup.ShouldContain(id.ToString());
        cut.Find(".fm-item-id").ShouldNotBeNull();
        cut.Find("button[aria-label='CopyToClipboard']").ShouldNotBeNull();
    }

    [Fact]
    public void PropertiesPanel_SingleFolder_ShowsId()
    {
        var id = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var cut = Render<PropertiesPanel>(p => p.Add(x => x.SelectedFolders, new List<FolderTreeNodeDto>
        {
            new() { Id = id, Name = "Invoices", Path = "/Invoices" }
        }));

        cut.Markup.ShouldContain(id.ToString());
        cut.Find(".fm-item-id button").ShouldNotBeNull();
    }

    [Fact]
    public void PropertiesPanel_PublicStructureFolder_ShowsPublicRow()
    {
        var cut = Render<PropertiesPanel>(p => p.Add(x => x.SelectedFolders, new List<FolderTreeNodeDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Name = "General Files",
                Path = "/general",
                StructureKey = "general",
                StructureIsPublicAccess = true
            }
        }));

        cut.Find(".fm-public-access").TextContent.ShouldContain("Yes");
        cut.Find(".fm-public-access").TextContent.ShouldContain("PublicStructureCaption");
    }

    [Fact]
    public void PropertiesPanel_PrivateStructureFile_HasNoPublicRow()
    {
        var cut = Render<PropertiesPanel>(p => p.Add(x => x.SelectedFiles, new List<FileItemDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Name = "notes.txt",
                OriginalName = "notes.txt",
                FileType = FileType.Document,
                MimeType = "text/plain",
                StructureKey = "private-docs",
                StructureIsPublicAccess = false
            }
        }));

        cut.Markup.ShouldNotContain("fm-public-access");
    }

    [Fact]
    public void FileStructureTable_ShowsPublicColumn()
    {
        var razor = Read("Components", "Structures", "FileStructureTable.razor");
        var header = razor.IndexOf("PublicAccess", StringComparison.Ordinal);
        var cell = razor.IndexOf("fm-structure-public", StringComparison.Ordinal);
        header.ShouldBeGreaterThan(0);
        cell.ShouldBeGreaterThan(header);
        razor.ShouldContain("structure.IsPublicAccess");
    }

    [Fact]
    public void PropertiesPanel_MultiSelect_NoId()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var cut = Render<PropertiesPanel>(p => p.Add(x => x.SelectedFiles, new List<FileItemDto>
        {
            new() { Id = first, Name = "a.txt", OriginalName = "a.txt", FileType = FileType.Document, MimeType = "text/plain" },
            new() { Id = second, Name = "b.txt", OriginalName = "b.txt", FileType = FileType.Document, MimeType = "text/plain" }
        }));

        cut.Markup.ShouldNotContain("fm-item-id");
        cut.Markup.ShouldNotContain(first.ToString());
        cut.Markup.ShouldNotContain(second.ToString());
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
