using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Hooshvare.Mcp;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsSavePageDraftCreateTests
{
    [Fact]
    public async Task SavePageDraft_without_a_page_id_does_not_look_up_the_new_page()
    {
        var pageId = Guid.NewGuid();
        var pages = Substitute.For<IPageAppService>();
        pages.CreateWithDraftAsync(Arg.Any<CreatePageDto>()).Returns(new CreatePageDraftResultDto
        {
            Page = new PageDto
            {
                Id = pageId,
                Slug = "nowruz",
                Kind = PageKind.Page,
                DefaultCulture = "fa"
            },
            Draft = new SavePageDraftResultDto
            {
                Variant = new PageVariantDto { Culture = "fa", DraftHtml = "<p>سلام</p>" },
                StyleWarnings = []
            }
        });
        pages.SaveDraftAsync(Arg.Any<Guid>(), Arg.Any<SavePageDraftDto>())
            .Returns<SavePageDraftResultDto>(_ => throw new BusinessException(CMSErrorCodes.PageNotFound));

        var features = Substitute.For<IFeatureChecker>();
        features.GetOrNullAsync(Arg.Any<string>()).Returns("100");
        var revisions = Substitute.For<IPageRevisionRepository>();
        revisions.GetCountSinceAsync(Arg.Any<PageRevisionSource>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(0L);
        var tool = new DraftTool();
        var services = new ServiceCollection();
        services.AddSingleton(pages);
        services.AddSingleton(new CmsQuotaService(
            features,
            Substitute.For<ICmsPendingActionRepository>(),
            revisions,
            Substitute.For<IPageRepository>(),
            Substitute.For<IClock>()));
        var editor = Substitute.For<CmsSectionEditor>(new CmsHtmlAnnotator());
        editor.GetOutline(Arg.Any<string>()).Returns([]);
        services.AddSingleton(editor);
        tool.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());

        var result = await tool.SavePageDraftAsync("کمپین نوروز", "<p>سلام</p>", culture: "fa", excerpt: "نوروز");

        result.GetType().GetProperty("PageId")!.GetValue(result).ShouldBe(pageId);
        await pages.DidNotReceive().SaveDraftAsync(Arg.Any<Guid>(), Arg.Any<SavePageDraftDto>());
        await pages.Received(1).CreateWithDraftAsync(Arg.Is<CreatePageDto>(dto =>
            dto.Source == PageRevisionSource.Hooshvare
            && dto.Html == "<p>سلام</p>"
            && dto.Excerpt == "نوروز"
            && dto.Culture == "fa"));
    }

    [Fact]
    public async Task CreateWithDraft_stays_in_the_current_unit_of_work()
    {
        var repository = Substitute.For<IPageRepository>();
        repository.FindBySlugAsync(Arg.Any<string>(), Arg.Any<PageKind?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns((Page?)null);
        repository.InsertAsync(Arg.Any<Page>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Page>());
        var user = Substitute.For<ICurrentUser>();
        var tenant = Substitute.For<ICurrentTenant>();
        var checker = Substitute.For<IPermissionChecker>();
        var draft = Substitute.For<CmsPageDraftService>(
            repository,
            Substitute.For<IPageRevisionRepository>(),
            Substitute.For<ICmsMediaUsageRepository>(),
            null!,
            null!,
            null!,
            checker,
            user,
            tenant,
            SimpleGuidGenerator.Instance,
            Substitute.For<IClock>());
        draft.SaveAsync(
                Arg.Any<Page>(),
                Arg.Any<PageVariant>(),
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<PageRevisionSource>(),
                Arg.Any<bool>())
            .Returns(call => new CmsDraftSaveResult
            {
                Variant = call.ArgAt<PageVariant>(1),
                StyleIssues = []
            });
        var provider = Substitute.For<CmsSiteSettingsProvider>(
            Substitute.For<ISiteSettingsRepository>(),
            SimpleGuidGenerator.Instance,
            tenant,
            Substitute.For<Volo.Abp.Settings.ISettingProvider>());
        provider.GetOrCreateAsync(Arg.Any<CancellationToken>()).Returns(new SiteSettings(Guid.NewGuid(), "fa"));
        var service = new PageAppService(
            repository,
            draft,
            null!,
            provider,
            null!,
            new CmsQuotaService(
                Substitute.For<IFeatureChecker>(),
                Substitute.For<ICmsPendingActionRepository>(),
                Substitute.For<IPageRevisionRepository>(),
                repository,
                Substitute.For<IClock>()),
            null!,
            checker);
        var unitOfWorkManager = Substitute.For<IUnitOfWorkManager>();
        var services = new ServiceCollection();
        services.AddSingleton(tenant);
        services.AddSingleton(user);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton(unitOfWorkManager);
        service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());

        var created = await service.CreateWithDraftAsync(new CreatePageDto
        {
            Kind = PageKind.Page,
            Slug = "nowruz",
            Culture = "fa",
            Title = "کمپین نوروز",
            Html = "<p>سلام</p>",
            Excerpt = "نوروز",
            Source = PageRevisionSource.Hooshvare
        });

        created.Page.Id.ShouldNotBe(Guid.Empty);
        created.Page.Slug.ShouldNotBeNullOrWhiteSpace();
        created.Draft.Variant.Culture.ShouldBe("fa");
        created.Draft.Variant.Excerpt.ShouldBe("نوروز");
        unitOfWorkManager.DidNotReceive().Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>());
        await draft.Received(1).SaveAsync(
            Arg.Any<Page>(),
            Arg.Any<PageVariant>(),
            "<p>سلام</p>",
            null,
            null,
            PageRevisionSource.Hooshvare,
            Arg.Any<bool>());
    }

    [DisableConventionalRegistration]
    private sealed class DraftTool : CmsDraftMcpAppService
    {
        protected override Task<string> BindPublishedFormsAsync(string? html)
        {
            return Task.FromResult(html ?? string.Empty);
        }
    }
}
