using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Media;
using Volo.Abp.UI.Navigation.Urls;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Editors;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsPostMediaAuthoringTests
{
    private static readonly Guid FileId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public void A_second_create_while_busy_does_not_start()
    {
        var gate = new CmsCreateGate();
        gate.TryEnter().ShouldBeTrue();
        gate.IsBusy.ShouldBeTrue();
        gate.TryEnter().ShouldBeFalse();
        gate.Exit();
        gate.IsBusy.ShouldBeFalse();
        gate.TryEnter().ShouldBeTrue();
    }

    [Theory]
    [InlineData(1, false, false, "Enter", false, true)]
    [InlineData(1, false, true, "Enter", false, false)]
    [InlineData(1, true, false, "Enter", false, false)]
    [InlineData(0, false, false, "Enter", false, false)]
    [InlineData(1, false, false, "Enter", true, false)]
    [InlineData(1, false, false, "Tab", false, false)]
    public void Enter_submits_only_the_idle_blank_create_step(
        int step,
        bool writeWithHooshvare,
        bool isBusy,
        string key,
        bool shift,
        bool accepts)
    {
        CmsCreateGate.AcceptsCreateShortcut(step, writeWithHooshvare, isBusy, key, shift).ShouldBe(accepts);
    }

    [Fact]
    public void Console_editor_copies_the_tenant_public_origin()
    {
        const string console = "https://console.sufichain.com/panel/cms/posts";
        CmsPublicMediaUrl.Absolute(console, "https://{{tenantName}}.sufichain.com", "acme", null, FileId, "Hero Photo.PNG")
            .ShouldBe("https://acme.sufichain.com/cms/media/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/hero-photo.png");
        CmsPublicMediaUrl.Absolute(console, "https://console.sufichain.com", "acme", null, FileId, "Hero Photo.PNG")
            .ShouldBe("https://acme.sufichain.com/cms/media/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/hero-photo.png");
        CmsPublicMediaUrl.Absolute(console, "https://acme.sufichain.com", "acme", "shop.example", FileId, null)
            .ShouldBe("https://shop.example/cms/media/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        CmsPublicMediaUrl.Absolute(console, "https://{{tenantName}}.sufichain.com", null, null, FileId, null)
            .ShouldBe("https://sufichain.com/cms/media/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        CmsPublicMediaUrl.ConfiguredPublicRoot("https://stage.sufichain.com", null)
            .ShouldBe("https://stage.sufichain.com");
        CmsPublicMediaUrl.ConfiguredPublicRoot(null, "https://stage.sufichain.com/public")
            .ShouldBe("https://stage.sufichain.com");
        CmsPublicMediaUrl.ConfiguredPublicRoot("https://{{tenantName}}.sufichain.com", "https://stage.sufichain.com")
            .ShouldBe("https://{{tenantName}}.sufichain.com");
        CmsPublicMediaUrl.ConfiguredPublicRoot("  ", "not-a-url").ShouldBeNull();
        CmsPublicMediaUrl.Absolute(
                console,
                CmsPublicMediaUrl.ConfiguredPublicRoot("https://stage.sufichain.com", null),
                null,
                null,
                FileId,
                null)
            .ShouldBe("https://stage.sufichain.com/cms/media/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        CmsUrls.Media(FileId, "Hero Photo.PNG")
            .ShouldBe("/cms/media/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/hero-photo.png");
    }

    [Fact]
    public async Task App_url_provider_is_used_instead_of_the_console_origin()
    {
        var appUrls = Substitute.For<IAppUrlProvider>();
        appUrls.GetUrlOrNullAsync(CmsPublicMediaUrl.PublicAppName, null).Returns("https://console.sufichain.com");
        var options = new AppUrlOptions();
        options.Applications[CmsPublicMediaUrl.PublicAppName].RootUrl = "https://{{tenantName}}.sufichain.com";
        var tenants = Substitute.For<ICmsTenantPublicHostSource>();
        tenants.GetCurrentAsync().Returns(new CmsTenantPublicHost { Label = "acme", CustomDomain = "shop.example" });
        var links = new CmsPublicMediaLinks(
            appUrls,
            Options.Create(options),
            Options.Create(new CmsPublicHostOptions()),
            tenants);

        var url = await links.GetAbsoluteAsync(FileId, "Hero Photo.PNG");

        url.ShouldBe("https://shop.example/cms/media/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/hero-photo.png");
        await appUrls.Received(1).GetUrlOrNullAsync(CmsPublicMediaUrl.PublicAppName, null);
    }

    [Fact]
    public void Inserted_image_keeps_typed_alt_then_file_alt_then_file_name()
    {
        CmsInsertImageDialog.ChooseAlt("  A courtyard  ", "from-file", "photo.png").ShouldBe("A courtyard");
        CmsInsertImageDialog.ChooseAlt("  ", "from-file", "photo.png").ShouldBe("from-file");
        CmsInsertImageDialog.ChooseAlt(null, null, "photo.png").ShouldBe("photo.png");
        CmsInsertImageDialog.ChooseAlt(null, null, "  ").ShouldBeNull();
    }

    [Fact]
    public async Task Post_toolbar_uses_cms_media_instead_of_a_raw_image_url()
    {
        var insert = new CmsPostImageInsertService();
        var services = new ServiceCollection();
        services.AddSingleton(insert);
        services.AddSingleton<IStringLocalizer<SufiCMSResource>, PassThroughCmsLocalizer>();
        services.AddSingleton<CmsPostImageToolbarContributor>();
        services.Configure<SbEditorOptions>(options => options.Contributors.Add(typeof(CmsPostImageToolbarContributor)));
        services.AddSingleton<IEditorToolbarService, EditorToolbarService>();
        var provider = services.BuildServiceProvider();
        var toolbar = provider.GetRequiredService<IEditorToolbarService>();

        var post = await toolbar.GetToolbarItemsAsync(scope: CmsPostImageToolbarContributor.ScopeName);
        post.ShouldNotContain(item => item.Id == "image");
        post.ShouldContain(item => item.Id == CmsPostImageToolbarContributor.ItemId);
        post.Single(item => item.Id == CmsPostImageToolbarContributor.ItemId).Tooltip.ShouldBe("CmsEditor:InsertImage");

        var other = await toolbar.GetToolbarItemsAsync(scope: "kb-article");
        other.ShouldContain(item => item.Id == "image");
        other.ShouldNotContain(item => item.Id == CmsPostImageToolbarContributor.ItemId);

        var requested = false;
        insert.InsertRequested += () =>
        {
            requested = true;
            return Task.CompletedTask;
        };
        var button = post.Single(item => item.Id == CmsPostImageToolbarContributor.ItemId);
        await button.OnClickAsync!(new EditorActionContext("editor", provider, Substitute.For<ISbEditorDocument>()));
        requested.ShouldBeTrue();
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void New_authoring_strings_are_localized(string culture)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(FindLocalization(culture)));
        var texts = document.RootElement.GetProperty("texts");
        texts.GetProperty("CmsEditor:InsertImage").GetString().ShouldNotBeNullOrWhiteSpace();
        texts.GetProperty("CmsEditor:PublicUrl").GetString().ShouldNotBeNullOrWhiteSpace();
        texts.GetProperty("CmsEditor:CopyUrl").GetString().ShouldNotBeNullOrWhiteSpace();
        texts.GetProperty("CmsEditor:UrlCopied").GetString().ShouldNotBeNullOrWhiteSpace();
        if (culture == "en")
        {
            texts.GetProperty("CmsEditor:InsertImage").GetString().ShouldBe("Insert image");
            texts.GetProperty("CmsEditor:CopyUrl").GetString().ShouldBe("Copy");
        }
    }

    private static string FindLocalization(string culture)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "src",
                "SufiChain.SufiPlatform.SufiCMS.Domain.Shared",
                "Localization",
                "Cms",
                culture + ".json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException($"CMS {culture} localization was not found from {AppContext.BaseDirectory}.");
    }

    private sealed class PassThroughCmsLocalizer : IStringLocalizer<SufiCMSResource>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
