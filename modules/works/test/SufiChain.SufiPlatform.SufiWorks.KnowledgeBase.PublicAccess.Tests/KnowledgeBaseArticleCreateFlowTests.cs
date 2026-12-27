using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Services;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Tags;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

/// <summary>Regression tests for sufi-chain#457 (KB article create with a category, a tag and an imported body).</summary>
public class KnowledgeBaseArticleCreateFlowTests
{
    private sealed class FastImportService : KBFileImportService
    {
        public FastImportService(IFileStorageIntegrationService storage)
            : base(storage, new KBArticleContentConverter())
        {
        }

        protected override TimeSpan[] RetryDelays { get; } = [TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero];
    }

    private static void StubImportFile(IFileStorageIntegrationService storage, Guid fileId, string fileName)
    {
        storage.GetAsync(fileId).Returns(new FileReferenceDto
        {
            Id = fileId,
            FileName = fileName,
            StructureKey = KnowledgeBaseConsts.ArticleAttachmentStructureKey,
            EntityType = KnowledgeBaseConsts.ArticleAttachmentEntityType
        });
    }

    [Fact]
    public async Task First_markdown_import_succeeds_when_the_upload_is_not_committed_yet()
    {
        var fileId = Guid.NewGuid();
        var markdown = "# پیشخوان\n\nصفحه اول پنل.";
        var storage = Substitute.For<IFileStorageIntegrationService>();
        StubImportFile(storage, fileId, "seller-dashboard.md");
        var calls = 0;
        storage.GetContentAsync(fileId).Returns(_ =>
        {
            calls++;
            if (calls == 1)
            {
                throw new EntityNotFoundException(typeof(object), fileId);
            }

            return Task.FromResult(new FileContentBytesDto
            {
                Id = fileId,
                FileName = "seller-dashboard.md",
                MimeType = "text/markdown",
                Content = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(markdown.Replace("\n", "\r\n"))]
            });
        });

        var body = await new FastImportService(storage).ConvertToMarkdownAsync(fileId);

        body.ShouldBe(markdown);
        calls.ShouldBe(2);
    }

    [Fact]
    public async Task Import_still_fails_for_an_unsupported_file_without_retrying()
    {
        var fileId = Guid.NewGuid();
        var storage = Substitute.For<IFileStorageIntegrationService>();
        StubImportFile(storage, fileId, "a.exe");
        storage.GetContentAsync(fileId).Returns(new FileContentBytesDto { Id = fileId, FileName = "a.exe", Content = [1] });

        await Should.ThrowAsync<Volo.Abp.BusinessException>(() => new FastImportService(storage).ConvertToMarkdownAsync(fileId));
        await storage.Received(1).GetContentAsync(fileId);
    }

    [Fact]
    public async Task Import_refuses_a_file_that_is_not_a_knowledge_base_upload()
    {
        var fileId = Guid.NewGuid();
        var storage = Substitute.For<IFileStorageIntegrationService>();
        storage.GetAsync(fileId).Returns(new FileReferenceDto
        {
            Id = fileId,
            FileName = "secret.md",
            StructureKey = "OtherStructure",
            EntityType = "Other.Entity"
        });

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() =>
            new FastImportService(storage).ConvertToMarkdownAsync(fileId));
        error.Code.ShouldBe(KnowledgeBaseErrorCodes.ArticleAttachmentNotFound);
        await storage.DidNotReceive().GetContentAsync(fileId);
    }

    [Theory]
    [InlineData("راهنمای فروشنده", "seller-guide", "راهنمای فروشنده")]
    [InlineData("SeededMenu:3f1c:Item:9a2b:DisplayName", "seller-guide", "Seller Guide")]
    [InlineData("", "getting-started", "Getting Started")]
    public void Category_picker_never_shows_raw_keys(string displayName, string slug, string expected)
    {
        KnowledgeBaseCategoryLabels.Resolve(displayName, slug, "kb-category").ShouldBe(expected);
    }

    [Fact]
    public void Create_defaults_to_the_selected_project()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        KnowledgeBaseEditorProjects.SelectCreateProject([a, b], b).ShouldBe(b);
        KnowledgeBasePublicRoutes.CreateArticle(b).ShouldEndWith($"?projectId={b}");
    }

    [Fact]
    public void Imported_body_with_bom_and_crlf_is_clean_markdown()
    {
        KnowledgeBaseImportText.Decode([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("# T\r\nbody")]).ShouldBe("# T\nbody");
        KnowledgeBaseImportText.Decode([0xFF, 0xFE, .. Encoding.Unicode.GetBytes("# T")]).ShouldBe("# T");
        KnowledgeBaseImportText.Decode(null).ShouldBe(string.Empty);
    }

    /// <summary>
    /// sufi-chain#457 acceptance: create an article with a category, a tag, the fa culture, public access and an
    /// imported Markdown body, and it saves. The import half runs first so the body really is the converted file.
    /// </summary>
    [Fact]
    public async Task Create_saves_the_article_with_the_category_language_visibility_and_imported_body()
    {
        var fixture = new CreateFlowFixture();
        var markdown = await fixture.ImportMarkdownAsync();

        var created = await fixture.Articles.CreateAsync(new CreateKBArticleDto
        {
            ProjectId = fixture.ProjectId,
            CategoryId = fixture.CategoryId,
            Title = "راهنمای فروشنده",
            Slug = "seller-guide",
            Content = markdown,
            LanguageCode = "fa",
            Visibility = ArticleVisibility.Public
        });

        created.Id.ShouldNotBe(Guid.Empty);
        created.ProjectId.ShouldBe(fixture.ProjectId);
        created.CategoryId.ShouldBe(fixture.CategoryId);
        created.LanguageCode.ShouldBe("fa");
        created.Visibility.ShouldBe(ArticleVisibility.Public);
        created.Status.ShouldBe(ArticleStatus.Draft);
        created.Content.ShouldBe(markdown);
        created.Content.ShouldContain("پیشخوان");

        // The tag is attached to the freshly created article after the save.
        await fixture.Tags.SyncTagsAsync(created.Id, new SyncKBArticleTagsInput { TagIds = [fixture.TagId] });
        await fixture.TagLinkRepository.Received(1).InsertAsync(
            Arg.Is<TagLink>(link =>
                link.TagId == fixture.TagId &&
                link.EntityId == created.Id &&
                link.EntityType == KBArticleTagConsts.EntityType),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// sufi-chain#457: the category picker is scoped to the selected project, and the write path must refuse a
    /// category that belongs to another project's menu instead of saving a cross-project article.
    /// </summary>
    [Fact]
    public async Task Create_rejects_a_category_from_another_project()
    {
        var fixture = new CreateFlowFixture();
        fixture.MenuItemRepository.ClearReceivedCalls();
        fixture.MenuItemRepository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new MenuItem(fixture.CategoryId, Guid.NewGuid(), KnowledgeBaseConsts.CategoryMenuItemName, "Foreign", "foreign"));

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => fixture.Articles.CreateAsync(new CreateKBArticleDto
        {
            ProjectId = fixture.ProjectId,
            CategoryId = fixture.CategoryId,
            Title = "Draft",
            Slug = "draft",
            Content = "body",
            LanguageCode = "fa"
        }));

        error.Code.ShouldBe("Sufi.Menus:MenuItemNotFound");
    }

    [Fact]
    public async Task Create_reports_a_missing_project_instead_of_a_database_error()
    {
        var fixture = new CreateFlowFixture();
        fixture.ProjectRepository.ClearReceivedCalls();
        fixture.ProjectRepository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns((HelpDeskProject?)null);

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => fixture.Articles.CreateAsync(new CreateKBArticleDto
        {
            ProjectId = Guid.NewGuid(),
            CategoryId = fixture.CategoryId,
            Title = "Draft",
            Slug = "draft",
            Content = "body",
            LanguageCode = "fa"
        }));

        error.Code.ShouldBe("SufiWorks:KB:ProjectNotFound");
    }

    [Fact]
    public async Task UpdateAsync_WithArticlesEditAndProjectGrant_SavesExistingDraft_WithoutCreateOrPublish()
    {
        var policy = typeof(KBArticleAppService)
            .GetMethod(nameof(KBArticleAppService.UpdateAsync))!
            .GetCustomAttributes<AuthorizeAttribute>()
            .Select(attribute => attribute.Policy)
            .Single();
        policy.ShouldBe(KnowledgeBasePermissions.Articles.Edit);

        var fixture = new CreateFlowFixture();
        var created = await fixture.Articles.CreateAsync(DraftInput(fixture));
        var updated = await fixture.Articles.UpdateAsync(created.Id, new UpdateKBArticleDto
        {
            LanguageCode = "fa",
            Title = "Updated draft",
            Slug = "seller-guide",
            Content = "saved body",
            CategoryId = fixture.CategoryId,
            Visibility = ArticleVisibility.Public
        });

        updated.Title.ShouldBe("Updated draft");
        updated.Content.ShouldBe("saved body");
        updated.Status.ShouldBe(ArticleStatus.Draft);
    }

    [Fact]
    public async Task SaveDraft_WithEditAndProjectGrant_DoesNotRequireTagLinksDefault()
    {
        typeof(KBArticleTagAppService).GetConstructors().Single().GetParameters()
            .Select(parameter => parameter.ParameterType)
            .ShouldNotContain(typeof(ITagLinkAppService));

        var fixture = new CreateFlowFixture();
        var created = await fixture.Articles.CreateAsync(DraftInput(fixture));
        await fixture.Tags.SyncTagsAsync(created.Id, new SyncKBArticleTagsInput { TagIds = [fixture.TagId] });

        await fixture.TagLinkRepository.Received(1).InsertAsync(
            Arg.Is<TagLink>(link => link.TagId == fixture.TagId && link.EntityId == created.Id),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SyncTags_UnchangedTags_DoesNotDemandTagLinks()
    {
        var fixture = new CreateFlowFixture();
        var created = await fixture.Articles.CreateAsync(DraftInput(fixture));
        fixture.TagLinkRepository.GetListByEntityAsync(
                Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns([new TagLink(Guid.NewGuid(), fixture.TagId, KBArticleTagConsts.EntityType, created.Id)]);
        fixture.TagLinkRepository.ClearReceivedCalls();

        await fixture.Tags.SyncTagsAsync(created.Id, new SyncKBArticleTagsInput { TagIds = [fixture.TagId] });

        await fixture.TagLinkRepository.DidNotReceive().InsertAsync(
            Arg.Any<TagLink>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await fixture.TagLinkRepository.DidNotReceive().DeleteAsync(
            Arg.Any<TagLink>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    private static CreateKBArticleDto DraftInput(CreateFlowFixture fixture) => new()
    {
        ProjectId = fixture.ProjectId,
        CategoryId = fixture.CategoryId,
        Title = "راهنمای فروشنده",
        Slug = "seller-guide",
        Content = "body",
        LanguageCode = "fa",
        Visibility = ArticleVisibility.Public
    };

    /// <summary>Wires the create path exactly as the editor calls it, with the category menu and storage stubbed.</summary>
    private sealed class CreateFlowFixture
    {
        public Guid ProjectId { get; } = Guid.NewGuid();
        public Guid CategoryId { get; } = Guid.NewGuid();
        public Guid TagId { get; } = Guid.NewGuid();

        public IHelpDeskProjectRepository ProjectRepository { get; } = Substitute.For<IHelpDeskProjectRepository>();
        public IKBArticleRepository ArticleRepository { get; } = Substitute.For<IKBArticleRepository>();
        public IMenuRepository MenuRepository { get; } = Substitute.For<IMenuRepository>();
        public IMenuItemRepository MenuItemRepository { get; } = Substitute.For<IMenuItemRepository>();
        public ITagLinkRepository TagLinkRepository { get; } = Substitute.For<ITagLinkRepository>();
        public ITagRepository TagRepository { get; } = Substitute.For<ITagRepository>();
        public KBArticleAppService Articles { get; }
        public KBArticleTagAppService Tags { get; }

        public CreateFlowFixture()
        {
            var project = new HelpDeskProject(ProjectId, "Support", "support");
            ProjectRepository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.ArgAt<Guid>(0) == ProjectId ? project : null);
            ProjectRepository.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(project);

            var menuId = Guid.NewGuid();
            MenuRepository.FindByNameAsync(
                    KnowledgeBaseConsts.CategoryMenuContextType,
                    Arg.Any<Guid?>(),
                    KnowledgeBaseConsts.CategoryMenuName,
                    Arg.Any<Guid?>(),
                    Arg.Any<bool>(),
                    Arg.Any<CancellationToken>())
                .Returns(new Menu(menuId, KnowledgeBaseConsts.CategoryMenuContextType, ProjectId, KnowledgeBaseConsts.CategoryMenuName, "Menu"));
            MenuItemRepository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(new MenuItem(CategoryId, menuId, KnowledgeBaseConsts.CategoryMenuItemName, "Guides", "guides"));

            ArticleRepository.FindBySlugAsync(
                    Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns((KBArticle?)null);
            KBArticle? inserted = null;
            ArticleRepository.InsertAsync(Arg.Any<KBArticle>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    inserted = call.Arg<KBArticle>();
                    return inserted;
                });
            ArticleRepository.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(_ => inserted!);

            var provider = Substitute.For<IKBStorageProvider>();
            provider.WriteArticleContentWithResultAsync(
                    Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
                .Returns(KBStorageWriteResult.LocalOnly());
            var resolver = Substitute.For<IKBStorageProviderResolver>();
            resolver.Resolve(Arg.Any<StorageType>()).Returns(provider);
            var policy = Substitute.For<IKBStoragePolicyChecker>();
            policy.GetEffectiveStorageTypeAsync(Arg.Any<StorageType>(), Arg.Any<CancellationToken>())
                .Returns(StorageType.LocalOnly);

            var lazy = LazyProvider();

            var manager = new KBArticleManager(
                ArticleRepository,
                MenuRepository,
                MenuItemRepository,
                new KBSlugGenerator())
            {
                LazyServiceProvider = lazy
            };
            var storageManager = new KBStorageManager(
                ProjectRepository,
                resolver,
                policy,
                Substitute.For<IClock>(),
                Substitute.For<ILogger<KBStorageManager>>())
            {
                LazyServiceProvider = lazy
            };

            Articles = new KBArticleAppService(
                ArticleRepository,
                Substitute.For<IKBArticleVersionRepository>(),
                ProjectRepository,
                manager,
                storageManager)
            {
                LazyServiceProvider = lazy
            };

            TagLinkRepository.GetListByEntityAsync(
                    Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
                .Returns([]);
            TagLinkRepository.InsertAsync(Arg.Any<TagLink>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<TagLink>());
            TagRepository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => new Tag(call.ArgAt<Guid>(0), "Guide", KBArticleTagConsts.TagScope));
            Tags = new KBArticleTagAppService(
                ArticleRepository,
                TagRepository,
                new TagManager(TagRepository),
                TagLinkRepository)
            {
                LazyServiceProvider = lazy
            };
        }

        /// <summary>Converts a UTF-8 BOM + CRLF Markdown upload into the body the editor inserts.</summary>
        public async Task<string> ImportMarkdownAsync()
        {
            var fileId = Guid.NewGuid();
            var storage = Substitute.For<IFileStorageIntegrationService>();
            StubImportFile(storage, fileId, "seller-guide.md");
            storage.GetContentAsync(fileId).Returns(new FileContentBytesDto
            {
                Id = fileId,
                FileName = "seller-guide.md",
                MimeType = "text/markdown",
                Content = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("# پیشخوان\r\n\r\nصفحه اول پنل.")]
            });

            return await new FastImportService(storage).ConvertToMarkdownAsync(fileId);
        }

        private static AbpLazyServiceProvider LazyProvider()
        {
            var services = new ServiceCollection();
            services.AddSingleton(Substitute.For<ICurrentTenant>());
            services.AddSingleton(Substitute.For<ICurrentUser>());
            services.AddSingleton(Substitute.For<IClock>());
            services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
            services.AddSingleton<IStringLocalizer>(new KeyLocalizer());
            services.AddSingleton<IStringLocalizerFactory>(new KeyLocalizerFactory());
            return new AbpLazyServiceProvider(services.BuildServiceProvider());
        }
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new KeyLocalizer();

        public IStringLocalizer Create(string baseName, string location) => new KeyLocalizer();
    }

    private sealed class KeyLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(System.Globalization.CultureInfo.InvariantCulture, name, arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}