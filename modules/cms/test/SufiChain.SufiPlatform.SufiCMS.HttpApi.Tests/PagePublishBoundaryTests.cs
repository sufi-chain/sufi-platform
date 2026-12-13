using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class PagePublishBoundaryTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task UpdateSeo_WithoutPublish_DoesNotChangeLiveMeta()
    {
        var (page, variant) = PublishedPage();
        variant.SetSeo("new meta", "new description", Guid.NewGuid(), "https://new.example", true);
        var service = await ServiceAsync(page);

        await service.UpdateSeoAsync(page.Id, new UpdatePageSeoDto
        {
            Culture = "en",
            MetaTitle = "newer meta",
            MetaDescription = "newer description",
            CanonicalUrl = "https://newer.example",
            NoIndex = true
        });

        variant.MetaTitleFor(draft: false).ShouldBe("old meta");
        variant.NoIndexFor(draft: false).ShouldBeFalse();
        variant.MetaTitleFor(draft: true).ShouldBe("newer meta");
        variant.HasUnpublishedChanges().ShouldBeTrue();
    }

    [Fact]
    public async Task UpdateSlug_OnPublishedPage_WithoutPublish_IsRefused()
    {
        var (page, _) = PublishedPage();
        var service = await ServiceAsync(page);

        var error = await Should.ThrowAsync<BusinessException>(() => service.UpdateAsync(page.Id, new UpdatePageDto
        {
            Slug = "renamed",
            ShowInNavigation = page.ShowInNavigation,
            NavigationOrder = page.NavigationOrder,
            TemplateId = page.TemplateId
        }));

        error.Code.ShouldBe(CMSErrorCodes.PublishPermissionRequired);
        page.Slug.ShouldBe("about");
    }

    [Fact]
    public async Task RemovePublishedVariant_WithoutPublish_IsRefused()
    {
        var (page, variant) = PublishedPage();
        var service = await ServiceAsync(page);

        var error = await Should.ThrowAsync<BusinessException>(() => service.RemoveVariantAsync(page.Id, "en"));

        error.Code.ShouldBe(CMSErrorCodes.PublishPermissionRequired);
        page.FindVariant("en").ShouldBe(variant);
    }

    [Fact]
    public void SaveDraft_Excerpt_NotLiveUntilPublish()
    {
        var (_, variant) = PublishedPage();
        variant.SetSummary("new excerpt", Guid.NewGuid());

        variant.ExcerptFor(draft: false).ShouldBe("old excerpt");
        variant.ExcerptFor(draft: true).ShouldBe("new excerpt");
        variant.HasUnpublishedChanges().ShouldBeTrue();
    }

    [Fact]
    public void McpSeoSaveDraftMeta_WithoutPublish_NotLive()
    {
        var (_, variant) = PublishedPage();
        variant.SetSeo("mcp meta", variant.MetaDescription, variant.OgImageFileId, variant.CanonicalUrl, variant.NoIndex);

        variant.MetaTitleFor(draft: false).ShouldBe("old meta");
        variant.MetaTitleFor(draft: true).ShouldBe("mcp meta");
    }

    [Fact]
    public void Publish_CopiesSeoAndSummary()
    {
        var (page, variant) = PublishedPage();
        var cover = Guid.NewGuid();
        variant.SetSummary("published excerpt", cover);
        variant.SetSeo("published meta", "published description", null, "https://live.example", true);

        page.Publish(Now.AddMinutes(1), _ => "hash", "en");

        variant.ExcerptFor(draft: false).ShouldBe("published excerpt");
        variant.CoverImageFileIdFor(draft: false).ShouldBe(cover);
        variant.MetaTitleFor(draft: false).ShouldBe("published meta");
        variant.CanonicalUrlFor(draft: false).ShouldBe("https://live.example");
        variant.NoIndexFor(draft: false).ShouldBeTrue();
        variant.HasUnpublishedChanges().ShouldBeFalse();
    }

    [Fact]
    public async Task PublishAsync_WithoutPermission_Forbidden()
    {
        var (page, _) = PublishedPage();
        var service = await ServiceAsync(page);
        typeof(PageAppService).GetMethod(nameof(PageAppService.PublishAsync))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Select(attribute => attribute.Policy)
            .ShouldContain(CMSPermissions.Pages.Publish);

        var error = await Should.ThrowAsync<BusinessException>(() => service.PublishAsync(page.Id, new PublishPageDto { Culture = "en" }));

        error.Code.ShouldBe(CMSErrorCodes.PublishPermissionRequired);
    }

    private static (Page Page, PageVariant Variant) PublishedPage()
    {
        var page = new Page(Guid.NewGuid(), PageKind.Page, "about", "en");
        var variant = page.AddVariant(Guid.NewGuid(), "en", "About");
        variant.SetSummary("old excerpt", null);
        variant.SetSeo("old meta", "old description", null, "https://old.example", false);
        variant.SetDraft("<p>old</p>", null, null, Now);
        page.Publish(Now, _ => "hash", "en");
        return (page, variant);
    }

    private static async Task<PageAppService> ServiceAsync(Page page)
    {
        var repository = Substitute.For<IPageRepository>();
        repository.FindAsync(page.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(page);
        repository.UpdateAsync(page, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(page);
        var user = Substitute.For<ICurrentUser>();
        user.Id.Returns((Guid?)null);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var checker = Substitute.For<IPermissionChecker>();
        checker.IsGrantedAsync(Arg.Any<string>()).Returns(false);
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
        draft.GetVariantAsync(page.Id, "en").Returns((page, page.FindVariant("en")!));
        var publisher = new CmsPagePublisher(repository, draft, checker, null!, SimpleGuidGenerator.Instance, tenant, Substitute.For<IClock>());
        var service = new PageAppService(repository, draft, publisher, null!, null!, null!, null!, checker);
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.CompleteAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var unitOfWorkManager = Substitute.For<IUnitOfWorkManager>();
        unitOfWorkManager.Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>()).Returns(unitOfWork);
        var services = new ServiceCollection();
        services.AddSingleton(tenant);
        services.AddSingleton(unitOfWorkManager);
        service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        await Task.CompletedTask;
        return service;
    }
}
