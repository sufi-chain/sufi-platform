using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks;

public class HelpDeskReleaseReviewTests
{
    [Fact]
    public void Soft_deleted_unique_keys_are_released_on_ef_and_mongo()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore/EntityFrameworkCore/LiveChatDbContextModelCreatingExtensions.cs"))
            .ShouldContain("b.HasIndex(x => x.ChatSessionId).IsUnique().HasFilter(\"[IsDeleted] = 0\")");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore/EntityFrameworkCore/LiveChatDbContextModelCreatingExtensions.cs"))
            .ShouldContain("b.HasIndex(x => new { x.TenantId, x.EmbedToken }).IsUnique().HasFilter(\"[IsDeleted] = 0\")");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EntityFrameworkCore/EntityFrameworkCore/KnowledgeBaseDbContextModelCreatingExtensions.cs"))
            .ShouldContain("b.HasIndex(x => new { x.ArticleId, x.LanguageCode }).IsUnique().HasFilter(\"[IsDeleted] = 0\")");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore/EntityFrameworkCore/TicketingDbContextModelCreatingExtensions.cs"))
            .ShouldContain("b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique().HasFilter(\"[IsDeleted] = 0\")");

        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.LiveChat.MongoDB/MongoDB/LiveChatMongoDbContextExtensions.cs"))
            .ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB/MongoDB/TicketingMongoDbContextExtensions.cs"))
            .ShouldContain("Name = \"IX_Ticket_TenantId_Number\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB/MongoDB/ITicketingMongoDbContext.cs"))
            .ShouldContain("IMongoCollection<TicketFinanceEventReceipt> TicketFinanceEventReceipts");
    }

    [Fact]
    public void Project_limit_and_rag_source_use_localized_error_codes()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.Application/Projects/HelpDeskProjectAppService.cs"))
            .ShouldContain("HelpDeskErrorCodes.MaxProjectsReached");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Application/AI/HelpDeskRagProjectCatalogIntegrationService.cs"))
            .ShouldContain("KnowledgeBaseErrorCodes.UnsupportedRagSource");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Application/AI/HelpDeskRagProjectCatalogIntegrationService.cs"))
            .ShouldContain("KnowledgeBaseErrorCodes.HooshvareRequired");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.Ticketing.Application/Intake/TicketIntakeAppService.cs"))
            .ShouldContain("[RemoteService(IsEnabled = false)]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.Ticketing.Application/Ai/TicketKbDraftAppService.cs"))
            .ShouldContain("[RemoteService(IsEnabled = false)]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Application/Feedback/KBArticleFeedbackAppService.cs"))
            .ShouldContain("KnowledgeBasePublicVisibility.IsArticlePubliclyVisible");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.Ticketing.Application/Files/TicketFileAppService.cs"))
            .ShouldContain("RequireOwningTicketAsync");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Application/Files/KBFileAppService.cs"))
            .ShouldContain("RequireOwningArticleAsync");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Application/Files/KBFileImportService.cs"))
            .ShouldContain("EnsureImportFileAsync");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.Ticketing.Domain/Repositories/ITicketRepository.cs"))
            .ShouldContain("FindByCommentIdAsync");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB/Repositories/MongoTicketRepository.cs"))
            .ShouldContain("!ticket.IsDeleted");
        File.ReadAllText(Find("SufiChain.SufiPlatform.SufiWorks.slnx"))
            .ShouldNotContain("DemoHost");
        File.ReadAllText(Find("SufiChain.SufiPlatform.SufiWorks.slnx"))
            .ShouldContain("SufiWorks.Ticketing.Application.Tests");
    }

    [Fact]
    public void Missing_locale_keys_are_present_in_every_culture()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            using var helpDesk = JsonDocument.Parse(File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.Domain.Shared/Localization/HelpDesk/" + culture + ".json")));
            var texts = helpDesk.RootElement.GetProperty("texts");
            texts.TryGetProperty("HelpDesk:ProjectKey", out _).ShouldBeTrue();
            texts.TryGetProperty("SufiChain.SufiPlatform.SufiWorks:MaxProjectsReached", out _).ShouldBeTrue();
            texts.TryGetProperty("SufiChain.SufiPlatform.SufiWorks:InvalidLanguageCode", out _).ShouldBeTrue();

            using var knowledgeBase = JsonDocument.Parse(File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Domain.Shared/Localization/KnowledgeBase/" + culture + ".json")));
            var kb = knowledgeBase.RootElement.GetProperty("texts");
            kb.TryGetProperty("KnowledgeBase:ArticleAttachmentNotFound", out _).ShouldBeTrue();
            kb.TryGetProperty("KnowledgeBase:ArticleVersionNotFound", out _).ShouldBeTrue();
            kb.TryGetProperty("KnowledgeBase:ProjectLanguageNotFound", out _).ShouldBeTrue();
            kb.TryGetProperty("KnowledgeBase:ArticleContentNotFound", out _).ShouldBeTrue();
            kb.TryGetProperty("SufiChain.SufiPlatform.SufiWorks.KnowledgeBase:UnsupportedRagSource", out _).ShouldBeTrue();
            kb.TryGetProperty("SufiChain.SufiPlatform.SufiWorks.KnowledgeBase:HooshvareRequired", out _).ShouldBeTrue();

            using var ticketing = JsonDocument.Parse(File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiWorks.Ticketing.Domain.Shared/Localization/Ticketing/" + culture + ".json")));
            var tickets = ticketing.RootElement.GetProperty("texts");
            tickets.TryGetProperty("Ticketing:IssueTypesHint", out _).ShouldBeTrue();
            tickets.TryGetProperty("Ticketing:Budgets", out _).ShouldBeTrue();
        }
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        foreach (var relative in new[]
        {
            "SufiChain.SufiPlatform.SufiWorks.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiWorks.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiWorks.Application.Contracts/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiWorks.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiWorks.EntityFrameworkCore/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiWorks.MongoDB/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiWorks.Blazor/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiWorks.Ticketing.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiWorks.LiveChat.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Application/FodyWeavers.xml"
        })
        {
            File.ReadAllText(Find(relative))
                .ShouldContain("ContinueOnCapturedContext=\"false\"");
        }

        File.ReadAllText(FindTest("SufiChain.SufiPlatform.SufiWorks.Ticketing.Application.Tests/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(FindTest("SufiChain.SufiPlatform.SufiWorks.Tests/PlatformHooshvareResolverTests.cs"))
            .ShouldContain("new HooshvareAvailabilityChecker(featureChecker)");
        File.ReadAllText(FindTest("SufiChain.SufiPlatform.SufiWorks.Tests/PlatformHooshvareResolverTests.cs"))
            .ShouldContain("using SufiChain.SufiPlatform.Features;");
    }

    private static string FindTest(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, "test/works", relative);
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }

    private static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, "modules/works/src", relative);
            if (File.Exists(path))
            {
                return path;
            }

            var slnx = Path.Combine(dir.FullName, "modules/works", relative);
            if (File.Exists(slnx))
            {
                return slnx;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
