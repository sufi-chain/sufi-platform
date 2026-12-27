using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using BlazorRoute = Microsoft.AspNetCore.Components.RouteAttribute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Controllers;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

public class KBArticleVersioningTests
{
    [Fact]
    public void Published_snapshot_records_number_content_title_author_and_time()
    {
        var tenantId = Guid.NewGuid();
        var article = new KBArticle(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), tenantId);
        article.AddTranslation(Guid.NewGuid(), "fa", "عنوان", "title", "متن منتشرشده");
        var publishedAt = new DateTime(2026, 11, 15, 8, 30, 0, DateTimeKind.Utc);

        var version = KBArticleVersion.CreateFromArticle(
            Guid.NewGuid(),
            article,
            article.GetTranslation("fa"),
            "release",
            publishedTime: publishedAt,
            authorName: "Ada Lovelace");

        version.VersionNumber.ShouldBe(1);
        version.Title.ShouldBe("عنوان");
        version.Content.ShouldBe("متن منتشرشده");
        version.AuthorName.ShouldBe("Ada Lovelace");
        version.CreatedBy.ShouldBeNull();
        version.PublishedTime.ShouldBe(publishedAt);
        version.TenantId.ShouldBe(tenantId);
        version.LanguageCode.ShouldBe("fa");
        version.IsDraft.ShouldBeFalse();
        version.IsPubliclyReadable().ShouldBeTrue();
        version.GetType().GetProperty(nameof(KBArticleVersion.Content))!.SetMethod!.IsPublic.ShouldBeFalse();
        version.GetType().GetProperty(nameof(KBArticleVersion.PublishedTime))!.SetMethod!.IsPublic.ShouldBeFalse();
    }

    [Fact]
    public void Archived_article_rejects_translation_updates_and_new_languages()
    {
        var article = new KBArticle(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        article.AddTranslation(Guid.NewGuid(), "fa", "عنوان", "title", "متن");
        article.Archive(DateTime.UtcNow);

        var update = Should.Throw<BusinessException>(() =>
            article.UpdateTranslation("fa", "تغییر", "متن", DateTime.UtcNow));
        update.Code.ShouldBe(KnowledgeBaseErrorCodes.CannotUpdateArchivedArticle);

        var added = Should.Throw<BusinessException>(() =>
            article.AddTranslation(Guid.NewGuid(), "en", "Title", "title-en", "Body"));
        added.Code.ShouldBe(KnowledgeBaseErrorCodes.CannotUpdateArchivedArticle);
    }

    [Fact]
    public void A_draft_edit_does_not_replace_the_published_translation()
    {
        var categoryId = Guid.NewGuid();
        var article = new KBArticle(Guid.NewGuid(), Guid.NewGuid(), categoryId);
        article.AddTranslation(Guid.NewGuid(), "fa", "عنوان زنده", "live", "متن زنده");
        article.Publish(DateTime.UtcNow);
        var translation = article.GetTranslation("fa");

        translation.SetDraft("عنوان پیش‌نویس", "متن پیش‌نویس", "live", ArticleVisibility.Public, categoryId);

        translation.Title.ShouldBe("عنوان زنده");
        translation.Content.ShouldBe("متن زنده");
        translation.HasDraft().ShouldBeTrue();
        translation.DraftTitle.ShouldBe("عنوان پیش‌نویس");
        translation.DraftContent.ShouldBe("متن پیش‌نویس");

        translation.ClearDraft();
        translation.HasDraft().ShouldBeFalse();
        translation.Title.ShouldBe("عنوان زنده");
    }

    [Fact]
    public void Draft_and_pending_rows_are_not_public_snapshots()
    {
        var draft = new KBArticleVersion(Guid.NewGuid(), Guid.NewGuid(), "en", 2, "Draft", "body", "saved", isDraft: true);
        draft.IsPubliclyReadable().ShouldBeFalse();

        var pending = new KBArticleVersion(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "en",
            3,
            "Pending",
            "body",
            KnowledgeBasePendingPublication.CommitPrefix + "\nslug\nPublic\n" + Guid.NewGuid().ToString("D"));
        pending.IsPubliclyReadable().ShouldBeFalse();
    }

    [Fact]
    public void Public_page_keeps_the_current_route_and_adds_a_version_route()
    {
        var routes = typeof(KnowledgeBaseArticle)
            .GetCustomAttributes<BlazorRoute>()
            .Select(attribute => attribute.Template)
            .ToList();

        routes.Contains("/kb/{ProjectKey}/{LanguageCode}/articles/{Slug}").ShouldBeTrue();
        routes.Contains("/kb/{ProjectKey}/{LanguageCode}/articles/{Slug}/v/{VersionNumber:int}").ShouldBeTrue();
    }

    [Fact]
    public void Public_api_exposes_the_version_route()
    {
        typeof(KBArticleController)
            .GetMethod(nameof(KBArticleController.GetPublishedVersionAsync))!
            .GetCustomAttribute<HttpGetAttribute>()!
            .Template
            .ShouldBe("public/{projectId:guid}/{languageCode}/{slug}/v/{versionNumber:int}");
    }
}
