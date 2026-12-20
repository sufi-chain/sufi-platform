using System.Globalization;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Categories;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Search;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Services;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public class PublicKnowledgeBaseAccessTests
{
    [Fact]
    public void Missing_flag_uses_the_single_default_constant()
    {
        var project = new HelpDeskProject(Guid.NewGuid(), "Support", "support");

        project.GetIsKnowledgeBasePublic().ShouldBe(HelpDeskConsts.DefaultIsKnowledgeBasePublic);
        HelpDeskConsts.DefaultIsKnowledgeBasePublic.ShouldBeFalse();
        project.IsPublicKnowledgeBase().ShouldBeFalse();
    }

    [Fact]
    public async Task Private_project_is_hidden_from_anonymous_project_reads()
    {
        var fixture = new Fixture();
        fixture.AddProject(fixture.PrivateProject);
        fixture.AddArticles(Published(fixture.PrivateProject.Id, "en", "Hidden article", "hidden-article", "must stay private"));

        await Should.ThrowAsync<EntityNotFoundException>(() => fixture.Projects.GetPublicAsync(fixture.PrivateProject.Id));
        await Should.ThrowAsync<EntityNotFoundException>(() => fixture.Projects.GetPublicBySlugAsync(fixture.PrivateProject.Slug));
        await Should.ThrowAsync<EntityNotFoundException>(() => fixture.Projects.GetDefaultPublicAsync());
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.GetBySlugAsync(fixture.PrivateProject.Id, "en", "hidden-article"));

        var list = await fixture.Articles.GetPublicListAsync(new GetKBArticlesInput
        {
            ProjectId = fixture.PrivateProject.Id,
            LanguageCode = "en",
            MaxResultCount = 20
        });
        list.TotalCount.ShouldBe(0);

        var search = await fixture.Search.SearchAsync(new KBSearchInput
        {
            Query = "Hidden",
            PublicOnly = true,
            IncludeFacets = false
        });
        search.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task Inactive_public_project_is_hidden()
    {
        var fixture = new Fixture();
        fixture.InactiveProject.SetIsKnowledgeBasePublic(true);
        fixture.InactiveProject.Deactivate();
        fixture.AddProject(fixture.InactiveProject);
        fixture.AddArticles(Published(fixture.InactiveProject.Id, "en", "Closed article", "closed-article", "hidden while inactive"));

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.GetBySlugAsync(fixture.InactiveProject.Id, "en", "closed-article"));
        await Should.ThrowAsync<EntityNotFoundException>(() => fixture.Projects.GetPublicAsync(fixture.InactiveProject.Id));
        await Should.ThrowAsync<EntityNotFoundException>(() => fixture.Projects.GetPublicBySlugAsync(fixture.InactiveProject.Slug));
        await Should.ThrowAsync<EntityNotFoundException>(() => fixture.Projects.GetDefaultPublicAsync());
    }

    [Fact]
    public async Task Internal_and_private_articles_are_not_returned_by_the_public_endpoint_or_search()
    {
        var fixture = new Fixture();
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.AddProject(fixture.PublicProject);

        var secretInternal = Published(fixture.PublicProject.Id, "en", "Internal payroll", "internal-payroll", "secret internal body");
        secretInternal.SetVisibility(ArticleVisibility.Internal);
        secretInternal.AddVersion(Version(secretInternal, "secret internal version"));

        var secretPrivate = Published(fixture.PublicProject.Id, "en", "Private payroll", "private-payroll", "secret private body");
        secretPrivate.SetVisibility(ArticleVisibility.Private);
        secretPrivate.AddVersion(Version(secretPrivate, "secret private version"));

        fixture.AddArticles(secretInternal, secretPrivate);

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "en", "internal-payroll"));
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "en", "private-payroll"));

        var list = await fixture.Articles.GetPublicListAsync(new GetKBArticlesInput
        {
            ProjectId = fixture.PublicProject.Id,
            LanguageCode = "en",
            MaxResultCount = 20
        });
        list.Items.ShouldBeEmpty();

        var search = await fixture.Search.SearchAsync(new KBSearchInput
        {
            ProjectId = fixture.PublicProject.Id,
            LanguageCode = "en",
            Query = "payroll",
            PublicOnly = true,
            IncludeFacets = false
        });
        search.Items.ShouldBeEmpty();

        var forcedPublic = await fixture.Search.SearchAsync(new KBSearchInput
        {
            ProjectId = fixture.PublicProject.Id,
            LanguageCode = "en",
            Query = "payroll",
            PublicOnly = false,
            Visibility = ArticleVisibility.Internal,
            IncludeFacets = false
        });
        forcedPublic.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task Public_article_on_a_public_active_project_is_returned()
    {
        var fixture = new Fixture();
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.AddProject(fixture.PublicProject);

        var article = Published(fixture.PublicProject.Id, "en", "Reset a password", "reset-password", "public steps");
        article.AddVersion(Version(article, "public version"));
        fixture.AddArticles(article);

        var detail = await fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "en", "reset-password");
        detail.Title.ShouldBe("Reset a password");
        detail.Content.ShouldBe("public steps");
        detail.VersionNumber.ShouldBeNull();

        var historical = await fixture.Articles.GetPublishedVersionAsync(fixture.PublicProject.Id, "en", "reset-password", 1);
        historical.Title.ShouldBe("Reset a password");
        historical.Content.ShouldBe("public steps");
        historical.VersionNumber.ShouldBe(1);

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.GetPublishedVersionAsync(fixture.PublicProject.Id, "en", "reset-password", 9));

        article.AddVersion(new KBArticleVersion(
            Guid.NewGuid(),
            article.Id,
            "en",
            2,
            "Draft title",
            "draft body",
            "kb-pending-publication\nreset-password\nPublic\n" + article.CategoryId.ToString("D"),
            isDraft: true));
        article.AddVersion(new KBArticleVersion(
            Guid.NewGuid(),
            article.Id,
            "en",
            3,
            "Foreign title",
            "foreign body",
            "release",
            publishedTime: DateTime.UtcNow,
            tenantId: Guid.NewGuid()));
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.GetPublishedVersionAsync(fixture.PublicProject.Id, "en", "reset-password", 2));
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.GetPublishedVersionAsync(fixture.PublicProject.Id, "en", "reset-password", 3));
        detail.LanguageCode.ShouldBe("en");
        detail.Languages.Single().Slug.ShouldBe("reset-password");

        var project = await fixture.Projects.GetPublicAsync(fixture.PublicProject.Id);
        project.IsKnowledgeBasePublic.ShouldBeTrue();
        project.Slug.ShouldBe("support");

        var bySlug = await fixture.Projects.GetPublicBySlugAsync("Support");
        bySlug.Id.ShouldBe(fixture.PublicProject.Id);

        var fallback = await fixture.Projects.GetDefaultPublicAsync();
        fallback.Id.ShouldBe(fixture.PublicProject.Id);

        var list = await fixture.Articles.GetPublicListAsync(new GetKBArticlesInput
        {
            ProjectId = fixture.PublicProject.Id,
            LanguageCode = "en",
            MaxResultCount = 20
        });
        list.Items.Single().Title.ShouldBe("Reset a password");

        var search = await fixture.Search.SearchAsync(new KBSearchInput
        {
            ProjectId = fixture.PublicProject.Id,
            LanguageCode = "en",
            Query = "password",
            PublicOnly = true,
            IncludeFacets = false
        });
        search.Items.Single().Title.ShouldBe("Reset a password");
    }

    [Fact]
    public async Task Default_public_project_skips_a_private_project_that_sorts_first()
    {
        var fixture = new Fixture();
        fixture.AddProject(fixture.PrivateProject);
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.AddProject(fixture.PublicProject);

        var project = await fixture.Projects.GetDefaultPublicAsync();

        project.Id.ShouldBe(fixture.PublicProject.Id);
    }

    [Fact]
    public void Anonymous_public_methods_stay_anonymous()
    {
        AllowsAnonymous(typeof(KBProjectAppService), nameof(KBProjectAppService.GetPublicAsync));
        AllowsAnonymous(typeof(KBProjectAppService), nameof(KBProjectAppService.GetPublicBySlugAsync));
        AllowsAnonymous(typeof(KBProjectAppService), nameof(KBProjectAppService.GetDefaultPublicAsync));
        AllowsAnonymous(typeof(KBArticleAppService), nameof(KBArticleAppService.GetPublicListAsync));
        AllowsAnonymous(typeof(KBArticleAppService), nameof(KBArticleAppService.GetRelatedPublicAsync));
        AllowsAnonymous(typeof(KBArticleAppService), nameof(KBArticleAppService.GetBySlugAsync));
        AllowsAnonymous(typeof(KBArticleAppService), nameof(KBArticleAppService.GetPublishedVersionAsync));
        AllowsAnonymous(typeof(KBArticleAppService), nameof(KBArticleAppService.IncrementViewCountAsync));
        AllowsAnonymous(typeof(KBPublicCategoryAppService), nameof(KBPublicCategoryAppService.GetCategoryTreeAsync));
        AllowsAnonymous(typeof(KBSearchAppService), nameof(KBSearchAppService.SearchAsync));
    }

    [Fact]
    public async Task Each_public_condition_is_required_and_misses_share_one_not_found()
    {
        var inactive = await HiddenBy(project =>
        {
            project.SetIsKnowledgeBasePublic(true);
            project.Deactivate();
        }, publish: true, visibility: ArticleVisibility.Public);
        var notPublic = await HiddenBy(_ => { }, publish: true, visibility: ArticleVisibility.Public);
        var draft = await HiddenBy(project => project.SetIsKnowledgeBasePublic(true), publish: false, visibility: ArticleVisibility.Public);
        var internalArticle = await HiddenBy(project => project.SetIsKnowledgeBasePublic(true), publish: true, visibility: ArticleVisibility.Internal);

        inactive.ShouldBeOfType<EntityNotFoundException>();
        notPublic.ShouldBeOfType<EntityNotFoundException>();
        draft.ShouldBeOfType<EntityNotFoundException>();
        internalArticle.ShouldBeOfType<EntityNotFoundException>();
        inactive.GetType().ShouldBe(notPublic.GetType());
        draft.GetType().ShouldBe(internalArticle.GetType());
    }

    [Fact]
    public async Task Language_the_project_does_not_offer_is_not_found()
    {
        var fixture = new Fixture();
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.PublicProject.SetLanguages(
        [
            new HelpDeskProjectLanguageDto { LanguageCode = "fa", DisplayName = "فارسی" }
        ]);
        fixture.PublicProject.SetDefaultLanguage("fa");
        fixture.AddProject(fixture.PublicProject);
        fixture.AddArticles(Published(fixture.PublicProject.Id, "en", "English only", "english-only", "not offered"));

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "en", "english-only"));
    }

    [Fact]
    public async Task Missing_translation_serves_the_project_default_language()
    {
        var fixture = new Fixture();
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.PublicProject.SetLanguages(
        [
            new HelpDeskProjectLanguageDto { LanguageCode = "fa", DisplayName = "فارسی" },
            new HelpDeskProjectLanguageDto { LanguageCode = "en", DisplayName = "English" }
        ]);
        fixture.PublicProject.SetDefaultLanguage("fa");
        fixture.AddProject(fixture.PublicProject);
        fixture.AddArticles(Published(fixture.PublicProject.Id, "fa", "پرسش", "qa", "متن فارسی"));
        var draft = new KBArticle(Guid.NewGuid(), fixture.PublicProject.Id, Guid.NewGuid());
        draft.AddTranslation(Guid.NewGuid(), "fa", "پیش‌نویس", "draft-qa", "هنوز منتشر نشده");
        fixture.AddArticles(draft);

        var english = await fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "en", "qa");
        english.LanguageCode.ShouldBe("fa");
        english.Title.ShouldBe("پرسش");
        english.Content.ShouldBe("متن فارسی");

        var arabic = await fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "ar", "qa");
        arabic.LanguageCode.ShouldBe("fa");
        arabic.Slug.ShouldBe("qa");

        var same = await fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "fa", "qa");
        same.Title.ShouldBe("پرسش");

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "en", "does-not-exist"));
        await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "en", "draft-qa"));
    }

    [Fact]
    public async Task Related_public_list_returns_the_other_published_article_in_the_same_category()
    {
        var fixture = new Fixture();
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.AddProject(fixture.PublicProject);

        var categoryId = Guid.NewGuid();
        var current = Published(fixture.PublicProject.Id, "en", "Tickets", "tickets", "body");
        current.MoveToCategory(categoryId);
        var sibling = Published(fixture.PublicProject.Id, "en", "Queues", "queues", "body");
        sibling.MoveToCategory(categoryId);
        var otherCategory = Published(fixture.PublicProject.Id, "en", "Billing", "billing", "body");
        fixture.AddArticles(current, sibling, otherCategory);

        var related = await fixture.Articles.GetRelatedPublicAsync(
            fixture.PublicProject.Id,
            current.Id,
            categoryId,
            "en");

        related.Items.Single().Slug.ShouldBe("queues");
    }

    [Fact]
    public async Task Public_summary_count_matches_the_anonymous_list()
    {
        var fixture = new Fixture();
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.AddProject(fixture.PublicProject);

        var visible = Published(fixture.PublicProject.Id, "en", "Visible", "visible", "shown");
        var draft = new KBArticle(Guid.NewGuid(), fixture.PublicProject.Id, Guid.NewGuid());
        draft.AddTranslation(Guid.NewGuid(), "en", "Draft", "draft", "not yet");
        var secret = Published(fixture.PublicProject.Id, "en", "Secret", "secret", "staff");
        secret.SetVisibility(ArticleVisibility.Internal);
        fixture.AddArticles(visible, draft, secret);

        var summary = await fixture.Articles.GetPublicVisibilitySummaryAsync(fixture.PublicProject.Id);
        var list = await fixture.Articles.GetPublicListAsync(new GetKBArticlesInput
        {
            ProjectId = fixture.PublicProject.Id,
            LanguageCode = "en",
            MaxResultCount = 20
        });

        summary.TotalArticleCount.ShouldBe(3);
        summary.PublicPublishedCount.ShouldBe(1);
        summary.PublicPublishedCount.ShouldBe((int)list.TotalCount);
        list.Items.Single().Slug.ShouldBe("visible");
    }

    [Fact]
    public async Task Private_project_summary_counts_articles_that_would_be_public()
    {
        var fixture = new Fixture();
        fixture.AddProject(fixture.PrivateProject);
        fixture.InactiveProject.SetIsKnowledgeBasePublic(true);
        fixture.InactiveProject.Deactivate();
        fixture.AddProject(fixture.InactiveProject);

        var visible = Published(fixture.PrivateProject.Id, "en", "Ready", "ready", "would be public");
        var draft = new KBArticle(Guid.NewGuid(), fixture.PrivateProject.Id, Guid.NewGuid());
        draft.AddTranslation(Guid.NewGuid(), "en", "Draft", "draft", "not yet");
        var secret = Published(fixture.PrivateProject.Id, "en", "Secret", "secret", "staff");
        secret.SetVisibility(ArticleVisibility.Internal);
        var inactiveVisible = Published(fixture.InactiveProject.Id, "en", "Closed", "closed-public", "inactive but public");
        fixture.AddArticles(visible, draft, secret, inactiveVisible);

        var summary = await fixture.Articles.GetPublicVisibilitySummaryAsync(fixture.PrivateProject.Id);
        summary.TotalArticleCount.ShouldBe(3);
        summary.PublicPublishedCount.ShouldBe(1);
        summary.Languages.Single(language => language.LanguageCode == "en").PublicPublishedCount.ShouldBe(1);

        var inactiveSummary = await fixture.Articles.GetPublicVisibilitySummaryAsync(fixture.InactiveProject.Id);
        inactiveSummary.PublicPublishedCount.ShouldBe(1);

        var list = await fixture.Articles.GetPublicListAsync(new GetKBArticlesInput
        {
            ProjectId = fixture.PrivateProject.Id,
            LanguageCode = "en",
            MaxResultCount = 20
        });
        list.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task Public_search_without_a_language_stays_inside_offered_languages()
    {
        var fixture = new Fixture();
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.PublicProject.SetLanguages(
        [
            new HelpDeskProjectLanguageDto { LanguageCode = "fa", DisplayName = "فارسی" }
        ]);
        fixture.PublicProject.SetDefaultLanguage("fa");
        fixture.AddProject(fixture.PublicProject);

        var article = Published(fixture.PublicProject.Id, "fa", "رمز عبور", "ramz", "راهنمای رمز");
        article.AddTranslation(Guid.NewGuid(), "de", "Geheim", "geheim", "nicht angeboten");
        fixture.AddArticles(article);

        var leaked = await fixture.Search.SearchWithFacetsAsync(new KBSearchInput
        {
            ProjectId = fixture.PublicProject.Id,
            Query = "Geheim",
            PublicOnly = true,
            IncludeFacets = true
        });
        leaked.Items.ShouldBeEmpty();

        var response = await fixture.Search.SearchWithFacetsAsync(new KBSearchInput
        {
            ProjectId = fixture.PublicProject.Id,
            Query = "رمز",
            PublicOnly = true,
            IncludeFacets = true
        });
        var result = response.Items.Single();
        result.LanguageCode.ShouldBe("fa");
        result.Snippet.ShouldNotBeNull();
        result.Snippet.ShouldContain("رمز");
        result.Snippet.ShouldNotContain("nicht");

        var languages = response.Facets.Single(facet => facet.Name == "language");
        languages.Values.Select(value => value.Value).ShouldBe(["fa"]);
    }

    [Fact]
    public void General_save_cannot_write_the_public_flag()
    {
        typeof(CreateHelpDeskProjectDto).GetProperty("IsKnowledgeBasePublic").ShouldBeNull();
        typeof(UpdateHelpDeskProjectDto).GetProperty("IsKnowledgeBasePublic").ShouldBeNull();
    }

    [Fact]
    public void Visitor_assistant_quotes_only_publicly_visible_articles()
    {
        HelpDeskConsts.VisitorAssistantQuotesPubliclyVisibleArticlesOnly.ShouldBeTrue();

        var projectId = Guid.Parse("00645343-64fd-0040-5478-3a23944a5697");
        var filters = new Dictionary<string, string>();
        HelpDeskVisitorAssistantQuoting.Apply(filters, projectId);

        filters["visibility"].ShouldBe(ArticleVisibility.Public.ToString());
        filters["status"].ShouldBe(ArticleStatus.Published.ToString());
        filters[HelpDeskConsts.KnowledgeBasePublicMetadataKey].ShouldBe("true");
        filters[HelpDeskVisitorAssistantQuoting.ProjectIdMetadataKey].ShouldBe(projectId.ToString("D"));
    }

    [Fact]
    public async Task Category_tree_is_the_same_not_found_unless_the_project_is_active_and_public()
    {
        var fixture = new Fixture();
        fixture.AddProject(fixture.PrivateProject);
        fixture.InactiveProject.SetIsKnowledgeBasePublic(true);
        fixture.InactiveProject.Deactivate();
        fixture.AddProject(fixture.InactiveProject);
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.AddProject(fixture.PublicProject);

        var missing = await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Categories.GetCategoryTreeAsync(Guid.NewGuid(), "en"));
        var privateProject = await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Categories.GetCategoryTreeAsync(fixture.PrivateProject.Id, "en"));
        var inactive = await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Categories.GetCategoryTreeAsync(fixture.InactiveProject.Id, "fa"));

        SameNotFound(missing, privateProject);
        SameNotFound(missing, inactive);
        missing.EntityType.ShouldBe(typeof(HelpDeskProject));
        await fixture.Menus.DidNotReceive().GetTreeAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<string>());

        var visible = Published(fixture.PublicProject.Id, "en", "Visible", "visible", "public steps");
        visible.MoveToCategory(fixture.MenuCategoryId);
        fixture.AddArticles(visible);

        var tree = await fixture.Categories.GetCategoryTreeAsync(fixture.PublicProject.Id, "en");
        tree.Single().DisplayName.ShouldBe(fixture.PublicProject.Id.ToString());
        fixture.ObservedMenuCulture.ShouldBe("en");
    }

    [Fact]
    public async Task Logged_out_visitor_gets_the_requested_language_list_and_category_tree()
    {
        var fixture = new Fixture();
        fixture.UseAnonymousUser();
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.PublicProject.SetLanguages(
        [
            new HelpDeskProjectLanguageDto { LanguageCode = "fa", DisplayName = "فارسی", Direction = LanguageDirection.RTL },
            new HelpDeskProjectLanguageDto { LanguageCode = "en", DisplayName = "English", Direction = LanguageDirection.LTR }
        ]);
        fixture.PublicProject.SetDefaultLanguage("fa");
        fixture.AddProject(fixture.PublicProject);

        var docsId = Guid.NewGuid();
        var guidesId = Guid.NewGuid();
        var billingId = Guid.NewGuid();
        fixture.MenuTree =
        [
            new PublicMenuItemTreeDto
            {
                Id = docsId,
                Name = "docs",
                Slug = "docs",
                DisplayName = "Docs",
                Children =
                [
                    new PublicMenuItemTreeDto
                    {
                        Id = guidesId,
                        Name = "guides",
                        Slug = "guides",
                        DisplayName = "Guides"
                    },
                    new PublicMenuItemTreeDto
                    {
                        Id = billingId,
                        Name = "billing",
                        Slug = "billing",
                        DisplayName = "Billing"
                    }
                ]
            }
        ];
        var faLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["fa"] = "راهنما"
        };
        fixture.LabelForCulture = culture =>
        {
            foreach (var candidate in MenuDisplayNamePlanner.CultureChain(culture, "fa"))
            {
                if (faLabels.TryGetValue(candidate, out var label))
                {
                    return label;
                }
            }

            return "Guides";
        };

        var faArticle = Published(fixture.PublicProject.Id, "fa", "نصب", "install", "راهنمای نصب");
        faArticle.MoveToCategory(guidesId);
        var enArticle = Published(fixture.PublicProject.Id, "en", "Billing", "billing", "pay the invoice");
        enArticle.MoveToCategory(billingId);
        var internalFa = Published(fixture.PublicProject.Id, "fa", "داخلی", "internal-fa", "staff only");
        internalFa.SetVisibility(ArticleVisibility.Internal);
        internalFa.MoveToCategory(guidesId);
        fixture.AddArticles(faArticle, enArticle, internalFa);

        fixture.CurrentUser.IsAuthenticated.ShouldBeFalse();

        var faList = await fixture.Articles.GetPublicListAsync(new GetKBArticlesInput
        {
            ProjectId = fixture.PublicProject.Id,
            LanguageCode = "fa",
            MaxResultCount = 20
        });
        faList.Items.Select(item => item.Slug).ShouldBe(["install"]);

        var faTree = await fixture.Categories.GetCategoryTreeAsync(fixture.PublicProject.Id, "fa");
        fixture.ObservedMenuCulture.ShouldBe("fa");
        faTree.Single().Slug.ShouldBe("docs");
        var faChild = faTree.Single().Children.Single();
        faChild.Slug.ShouldBe("guides");
        faChild.DisplayName.ShouldBe("راهنما");

        var enList = await fixture.Articles.GetPublicListAsync(new GetKBArticlesInput
        {
            ProjectId = fixture.PublicProject.Id,
            LanguageCode = "en",
            MaxResultCount = 20
        });
        enList.Items.Select(item => item.Slug).ShouldBe(["billing"]);

        var enTree = await fixture.Categories.GetCategoryTreeAsync(fixture.PublicProject.Id, "en");
        fixture.ObservedMenuCulture.ShouldBe("en");
        enTree.Single().Children.Single().Slug.ShouldBe("billing");
        enTree.Single().Children.Single().DisplayName.ShouldBe("راهنما");

        var fallbackList = await fixture.Articles.GetPublicListAsync(new GetKBArticlesInput
        {
            ProjectId = fixture.PublicProject.Id,
            LanguageCode = "de",
            MaxResultCount = 20
        });
        fallbackList.Items.ShouldBeEmpty();

        var fallbackTree = await fixture.Categories.GetCategoryTreeAsync(fixture.PublicProject.Id, "de");
        fixture.ObservedMenuCulture.ShouldBe("fa");
        fallbackTree.Single().Children.Single().Slug.ShouldBe("guides");
        fallbackTree.SelectMany(node => new[] { node }.Concat(node.Children)).Select(node => node.Slug)
            .ShouldNotContain("billing");
    }

    [Fact]
    public async Task View_count_is_the_same_not_found_unless_the_article_is_publicly_visible()
    {
        var fixture = new Fixture();
        fixture.AddProject(fixture.PrivateProject);
        fixture.InactiveProject.SetIsKnowledgeBasePublic(true);
        fixture.InactiveProject.Deactivate();
        fixture.AddProject(fixture.InactiveProject);
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.AddProject(fixture.PublicProject);

        var privateArticle = Published(fixture.PrivateProject.Id, "en", "Hidden", "hidden", "stay hidden");
        var inactiveArticle = Published(fixture.InactiveProject.Id, "en", "Closed", "closed", "stay closed");
        var draft = new KBArticle(Guid.NewGuid(), fixture.PublicProject.Id, Guid.NewGuid());
        draft.AddTranslation(Guid.NewGuid(), "en", "Draft", "draft", "not yet");
        var internalArticle = Published(fixture.PublicProject.Id, "en", "Internal", "internal", "staff only");
        internalArticle.SetVisibility(ArticleVisibility.Internal);
        var visible = Published(fixture.PublicProject.Id, "en", "Visible", "visible", "public steps");
        fixture.AddArticles(privateArticle, inactiveArticle, draft, internalArticle, visible);

        var missing = await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.IncrementViewCountAsync(Guid.NewGuid()));
        var hidden = await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.IncrementViewCountAsync(privateArticle.Id));
        var inactive = await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.IncrementViewCountAsync(inactiveArticle.Id));
        var unpublished = await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.IncrementViewCountAsync(draft.Id));
        var staffOnly = await Should.ThrowAsync<EntityNotFoundException>(() =>
            fixture.Articles.IncrementViewCountAsync(internalArticle.Id));

        SameNotFound(missing, hidden);
        SameNotFound(missing, inactive);
        SameNotFound(missing, unpublished);
        SameNotFound(missing, staffOnly);
        missing.EntityType.ShouldBe(typeof(KBArticle));

        privateArticle.ViewCount.ShouldBe(0);
        inactiveArticle.ViewCount.ShouldBe(0);
        draft.ViewCount.ShouldBe(0);
        internalArticle.ViewCount.ShouldBe(0);

        await fixture.Articles.IncrementViewCountAsync(visible.Id);
        visible.ViewCount.ShouldBe(1);
    }

    [Fact]
    public async Task Public_article_returns_only_current_offered_content()
    {
        var fixture = new Fixture();
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        fixture.PublicProject.SetLanguages(
        [
            new HelpDeskProjectLanguageDto { LanguageCode = "en", DisplayName = "English" },
            new HelpDeskProjectLanguageDto { LanguageCode = "fa", DisplayName = "فارسی" }
        ]);
        fixture.AddProject(fixture.PublicProject);

        var article = Published(fixture.PublicProject.Id, "en", "Reset a password", "reset-password", "public steps");
        article.AddTranslation(Guid.NewGuid(), "fa", "بازنشانی", "reset-fa", "متن فارسی");
        article.AddTranslation(Guid.NewGuid(), "de", "Geheim", "geheim", "nicht angeboten");
        var authorId = Guid.NewGuid();
        article.CreatorId = authorId;
        article.LastModifierId = Guid.NewGuid();
        article.AddVersion(KBArticleVersion.CreateFromArticle(
            Guid.NewGuid(),
            article,
            article.FindTranslation("en")!,
            "internal commit",
            "abc123deadbeef",
            authorId));
        var fileId = Guid.NewGuid();
        article.AddAttachment(fileId, "payroll.pdf", 4096, "application/pdf", DateTime.UtcNow);
        fixture.AddArticles(article);

        var articleDto = await fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "en", "reset-password");

        articleDto.Content.ShouldBe("public steps");
        articleDto.LanguageCode.ShouldBe("en");
        articleDto.VersionNumber.ShouldBeNull();
        articleDto.AuthorName.ShouldBeNull();
        articleDto.PublishedTime.ShouldBeNull();
        articleDto.Languages.Select(language => language.LanguageCode).ToList().ShouldBe(["en", "fa"]);
        articleDto.Languages.Single(language => language.LanguageCode == "fa").Slug.ShouldBe("reset-fa");
        PropertyNames(typeof(KBPublicArticleDto)).ShouldBe(
        [
            "AuthorName",
            "CategoryId",
            "Content",
            "CreationTime",
            "Id",
            "LanguageCode",
            "Languages",
            "LastModificationTime",
            "ProjectId",
            "PublishedTime",
            "Slug",
            "Title",
            "VersionNumber"
        ]);
        PropertyNames(typeof(KBPublicArticleLanguageDto)).ShouldBe(["LanguageCode", "Slug", "Title"]);

        var dumped = JsonSerializer.Serialize(articleDto, new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
        dumped.ShouldContain("public steps");
        dumped.ShouldContain("بازنشانی");
        dumped.ShouldNotContain("متن فارسی");
        dumped.ShouldNotContain("nicht angeboten");
        dumped.ShouldNotContain("Geheim");
        dumped.ShouldNotContain("internal commit");
        dumped.ShouldNotContain("abc123deadbeef");
        dumped.ShouldNotContain(authorId.ToString());
        dumped.ShouldNotContain(fileId.ToString());
        dumped.ShouldNotContain("payroll.pdf");
        AssertNoAuditIdentity(dumped, typeof(KBPublicArticleDto));
    }

    [Fact]
    public async Task Anonymous_catalog_responses_omit_audit_and_user_ids()
    {
        var fixture = new Fixture();
        fixture.PublicProject.SetIsKnowledgeBasePublic(true);
        var creatorId = Guid.NewGuid();
        var modifierId = Guid.NewGuid();
        var deleterId = Guid.NewGuid();
        fixture.PublicProject.CreatorId = creatorId;
        fixture.PublicProject.LastModifierId = modifierId;
        fixture.PublicProject.DeleterId = deleterId;
        fixture.AddProject(fixture.PublicProject);

        var article = Published(fixture.PublicProject.Id, "en", "Reset a password", "reset-password", "public steps");
        article.CreatorId = creatorId;
        article.LastModifierId = modifierId;
        article.DeleterId = deleterId;
        fixture.AddArticles(article);

        var list = await fixture.Articles.GetPublicListAsync(new GetKBArticlesInput
        {
            ProjectId = fixture.PublicProject.Id,
            LanguageCode = "en",
            MaxResultCount = 20
        });
        var project = await fixture.Projects.GetPublicAsync(fixture.PublicProject.Id);
        var detail = await fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "en", "reset-password");

        list.Items.Single().Title.ShouldBe("Reset a password");
        project.Name.ShouldBe("Support");
        detail.Title.ShouldBe("Reset a password");

        var adminList = await fixture.Articles.GetListAsync(new GetKBArticlesInput
        {
            ProjectId = fixture.PublicProject.Id,
            LanguageCode = "en",
            MaxResultCount = 20
        });
        adminList.Items.Single().CreatorId.ShouldBe(creatorId);
        adminList.Items.Single().LastModifierId.ShouldBe(modifierId);
        adminList.Items.Single().DeleterId.ShouldBe(deleterId);

        AssertNoAuditIdentity(Serialize(list), typeof(KBPublicArticleListDto), creatorId, modifierId, deleterId);
        AssertNoAuditIdentity(Serialize(project), typeof(KBPublicProjectDto), creatorId, modifierId, deleterId);
        AssertNoAuditIdentity(Serialize(detail), typeof(KBPublicArticleDto), creatorId, modifierId, deleterId);

        var menuSource = new MenuItemTreeDto
        {
            DisplayName = "Home",
            TenantId = Guid.NewGuid(),
            CreatorId = creatorId,
            LastModifierId = modifierId,
            DeleterId = deleterId,
            PermissionName = null
        };
        var secret = new MenuItemTreeDto
        {
            DisplayName = "Admin",
            PermissionName = "Menus.Manage",
            CreatorId = Guid.NewGuid()
        };
        var tree = PublicMenuPresentation.ToTree([menuSource, secret]);
        tree.Select(item => item.DisplayName).ShouldBe(["Home"]);
        AssertNoAuditIdentity(Serialize(tree), typeof(PublicMenuItemDto), creatorId, modifierId, deleterId);
        typeof(PublicMenuItemDto).GetProperty("PermissionName").ShouldBeNull();
        typeof(PublicMenuItemDto).GetProperty("TenantId").ShouldBeNull();
    }

    private static async Task<Exception> HiddenBy(
        Action<HelpDeskProject> configure,
        bool publish,
        ArticleVisibility visibility)
    {
        var fixture = new Fixture();
        configure(fixture.PublicProject);
        fixture.AddProject(fixture.PublicProject);
        var article = new KBArticle(Guid.NewGuid(), fixture.PublicProject.Id, Guid.NewGuid());
        article.AddTranslation(Guid.NewGuid(), "en", "Gate", "gate", "body");
        if (publish)
        {
            article.Publish(DateTime.UtcNow);
        }

        article.SetVisibility(visibility);
        fixture.AddArticles(article);

        return await Should.ThrowAsync<Exception>(() =>
            fixture.Articles.GetBySlugAsync(fixture.PublicProject.Id, "en", "gate"));
    }

    private static void SameNotFound(EntityNotFoundException left, EntityNotFoundException right)
    {
        left.GetType().ShouldBe(right.GetType());
        left.EntityType.ShouldBe(right.EntityType);
        left.Id.ShouldBeNull();
        right.Id.ShouldBeNull();
        left.Message.ShouldBe(right.Message);
    }

    private static string Serialize(object value)
    {
        return JsonSerializer.Serialize(value, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
    }

    private static void AssertNoAuditIdentity(string json, Type dtoType, params Guid[] hiddenIds)
    {
        foreach (var name in new[] { "CreatorId", "LastModifierId", "DeleterId", "IsDeleted", "DeletionTime", "TenantId" })
        {
            dtoType.GetProperty(name).ShouldBeNull();
            json.ShouldNotContain($"\"{JsonNamingPolicy.CamelCase.ConvertName(name)}\"");
        }

        foreach (var id in hiddenIds)
        {
            json.ShouldNotContain(id.ToString());
        }
    }

    private static List<string> PropertyNames(Type type)
    {
        return type.GetProperties().Select(property => property.Name).OrderBy(name => name).ToList();
    }

    private static void AllowsAnonymous(Type type, string methodName)
    {
        type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(method => method.Name == methodName && method.GetParameters().All(parameter => parameter.ParameterType != typeof(CancellationToken)))
            .Single()
            .GetCustomAttribute<AllowAnonymousAttribute>()
            .ShouldNotBeNull();
    }

    private static KBArticle Published(Guid projectId, string languageCode, string title, string slug, string content)
    {
        var article = new KBArticle(Guid.NewGuid(), projectId, Guid.NewGuid());
        article.AddTranslation(Guid.NewGuid(), languageCode, title, slug, content);
        article.Publish(DateTime.UtcNow);
        return article;
    }

    private static KBArticleVersion Version(KBArticle article, string commitMessage)
    {
        var translation = article.Translations.Single();
        return KBArticleVersion.CreateFromArticle(Guid.NewGuid(), article, translation, commitMessage);
    }

    private sealed class Fixture
    {
        public HelpDeskProject PublicProject { get; } = new(Guid.NewGuid(), "Support", "support");
        public HelpDeskProject PrivateProject { get; } = new(Guid.NewGuid(), "Alpha private", "alpha-private");
        public HelpDeskProject InactiveProject { get; } = new(Guid.NewGuid(), "Closed", "closed");
        public KBProjectAppService Projects { get; }
        public KBArticleAppService Articles { get; }
        public KBPublicCategoryAppService Categories { get; }
        public IPublicMenuAppService Menus { get; }
        public KBSearchAppService Search { get; }
        public ICurrentUser CurrentUser { get; }
        public Guid MenuCategoryId { get; } = Guid.NewGuid();
        public List<PublicMenuItemTreeDto>? MenuTree { get; set; }
        public Func<string, string>? LabelForCulture { get; set; }
        public string? ObservedMenuCulture { get; private set; }
        public IHelpDeskProjectRepository ProjectRepository => _projectRepository;

        private readonly List<HelpDeskProject> _projects = [];
        private readonly List<KBArticle> _articles = [];
        private readonly IHelpDeskProjectRepository _projectRepository = Substitute.For<IHelpDeskProjectRepository>();
        private readonly IKBArticleRepository _articleRepository = Substitute.For<IKBArticleRepository>();
        private readonly IKBArticleVersionRepository _versionRepository = Substitute.For<IKBArticleVersionRepository>();

        public Fixture()
        {
            _projectRepository.GetListAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(_ => _projects.ToList());
            _projectRepository.GetActiveListAsync(Arg.Any<CancellationToken>())
                .Returns(_ => _projects.Where(project => project.IsActive).ToList());
            _projectRepository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => _projects.FirstOrDefault(project => project.Id == call.ArgAt<Guid>(0)));
            _projectRepository.FindBySlugAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => _projects.FirstOrDefault(project =>
                    string.Equals(project.Slug, call.ArgAt<string>(0), StringComparison.OrdinalIgnoreCase)));

            _articleRepository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => _articles.FirstOrDefault(article => article.Id == call.ArgAt<Guid>(0)));
            _articleRepository.GetListAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(_ => _articles.ToList());
            _articleRepository.GetListWithTranslationsAsync(Arg.Any<CancellationToken>())
                .Returns(_ => _articles.ToList());
            _articleRepository.FindBySlugAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<string>(),
                    Arg.Any<string>(),
                    Arg.Any<bool>(),
                    Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var projectId = call.ArgAt<Guid>(0);
                    var languageCode = call.ArgAt<string>(1);
                    var slug = call.ArgAt<string>(2);
                    return _articles.FirstOrDefault(article =>
                        article.ProjectId == projectId &&
                        article.Translations.Any(translation =>
                            string.Equals(translation.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(translation.Slug, slug, StringComparison.OrdinalIgnoreCase)));
                });

            var assignments = Substitute.For<IProjectAiWorkspaceAssignmentRepository>();
            assignments.GetListByProjectAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns(new List<ProjectAiWorkspaceAssignment>());
            var mapper = Substitute.For<HelpDeskProjectAiWorkspaceAssignmentDtoMapper>(
                Substitute.For<IHooshvareDefinitionRepository>(),
                new HooshvareBusinessLocalizationService(Substitute.For<Microsoft.Extensions.Localization.IStringLocalizerFactory>()),
                Substitute.For<IHooshvareWorkspaceResolver>());
            mapper.MapListAsync(Arg.Any<IEnumerable<ProjectAiWorkspaceAssignment>>(), Arg.Any<CancellationToken>())
                .Returns([]);

            Menus = Substitute.For<IPublicMenuAppService>();
            Menus.GetTreeAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<string>())
                .Returns(call =>
                {
                    ObservedMenuCulture = CultureInfo.CurrentUICulture.Name;
                    var source = MenuTree ??
                    [
                        new PublicMenuItemTreeDto
                        {
                            Id = MenuCategoryId,
                            DisplayName = call.ArgAt<Guid?>(1)?.ToString() ?? string.Empty
                        }
                    ];
                    var copy = source.Select(CloneMenu).ToList();
                    if (LabelForCulture != null)
                    {
                        ApplyLabel(copy, LabelForCulture(ObservedMenuCulture));
                    }

                    return copy;
                });
            var currentUser = Substitute.For<ICurrentUser>();
            currentUser.IsAuthenticated.Returns(true);
            CurrentUser = currentUser;
            Categories = new KBPublicCategoryAppService(
                _projectRepository,
                _articleRepository,
                Menus,
                Substitute.For<IMenuRepository>(),
                Substitute.For<IMenuItemRepository>());
            Projects = new KBProjectAppService(_projectRepository, assignments, mapper);
            _versionRepository.FindByVersionNumberAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<int>(),
                    Arg.Any<string?>(),
                    Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var articleId = call.ArgAt<Guid>(0);
                    var versionNumber = call.ArgAt<int>(1);
                    var languageCode = call.ArgAt<string?>(2);
                    var article = _articles.FirstOrDefault(item => item.Id == articleId);
                    return article?.Versions.FirstOrDefault(version =>
                        version.VersionNumber == versionNumber &&
                        (string.IsNullOrWhiteSpace(languageCode) ||
                         string.Equals(version.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase)));
                });

            Articles = new KBArticleAppService(
                _articleRepository,
                _versionRepository,
                _projectRepository,
                Substitute.For<KBArticleManager>(
                    _articleRepository,
                    Substitute.For<IMenuRepository>(),
                    Substitute.For<IMenuItemRepository>(),
                    Substitute.For<KBSlugGenerator>(),
                    Substitute.For<IKnowledgeBasePublicationGuard>()),
                Substitute.For<KBStorageManager>(
                    _projectRepository,
                    Substitute.For<IKBStorageProviderResolver>(),
                    Substitute.For<IKBStoragePolicyChecker>(),
                    Substitute.For<IClock>(),
                    Substitute.For<ILogger<KBStorageManager>>()));
            Search = new TestableSearchService(_articleRepository, _projectRepository, new EmptyDistributedCache());
        }

        public void UseAnonymousUser()
        {
            CurrentUser.IsAuthenticated.Returns(false);
            CurrentUser.Id.Returns((Guid?)null);
            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<ICurrentUser>().Returns(CurrentUser);
            Categories.LazyServiceProvider = lazy;
            Articles.LazyServiceProvider = lazy;
        }

        public void AddProject(HelpDeskProject project)
        {
            _projects.Add(project);
        }

        private static PublicMenuItemTreeDto CloneMenu(PublicMenuItemTreeDto source)
        {
            return new PublicMenuItemTreeDto
            {
                Id = source.Id,
                MenuId = source.MenuId,
                ParentId = source.ParentId,
                Name = source.Name,
                DisplayName = source.DisplayName,
                Slug = source.Slug,
                Description = source.Description,
                DisplayOrder = source.DisplayOrder,
                Children = source.Children.Select(CloneMenu).ToList()
            };
        }

        private static void ApplyLabel(IEnumerable<PublicMenuItemTreeDto> nodes, string label)
        {
            foreach (var node in nodes)
            {
                node.DisplayName = label;
                ApplyLabel(node.Children, label);
            }
        }

        public void AddArticles(params KBArticle[] articles)
        {
            _articles.AddRange(articles);
        }
    }

    private sealed class TestableSearchService : KBSearchAppService
    {
        public TestableSearchService(
            IKBArticleRepository articleRepository,
            IHelpDeskProjectRepository projectRepository,
            IDistributedCache distributedCache)
            : base(articleRepository, projectRepository, distributedCache)
        {
            var tenant = Substitute.For<ICurrentTenant>();
            tenant.Id.Returns((Guid?)null);
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc));
            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
            lazy.LazyGetRequiredService<IClock>().Returns(clock);
            LazyServiceProvider = lazy;
        }
    }

    private sealed class EmptyDistributedCache : IDistributedCache
    {
        public byte[]? Get(string key) => null;
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult<byte[]?>(null);
        public void Refresh(string key) { }
        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public void Remove(string key) { }
        public Task RemoveAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) { }
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => Task.CompletedTask;
    }
}
