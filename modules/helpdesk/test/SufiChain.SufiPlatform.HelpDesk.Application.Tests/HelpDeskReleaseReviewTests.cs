using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class HelpDeskReleaseReviewTests
{
    [Fact]
    public void Soft_deleted_unique_keys_are_released_on_ef_and_mongo()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.LiveChat.EntityFrameworkCore/EntityFrameworkCore/LiveChatDbContextModelCreatingExtensions.cs"))
            .ShouldContain("b.HasIndex(x => x.ChatSessionId).IsUnique().HasFilter(\"[IsDeleted] = 0\")");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.LiveChat.EntityFrameworkCore/EntityFrameworkCore/LiveChatDbContextModelCreatingExtensions.cs"))
            .ShouldContain("b.HasIndex(x => new { x.TenantId, x.EmbedToken }).IsUnique().HasFilter(\"[IsDeleted] = 0\")");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.EntityFrameworkCore/EntityFrameworkCore/KnowledgeBaseDbContextModelCreatingExtensions.cs"))
            .ShouldContain("b.HasIndex(x => new { x.ArticleId, x.LanguageCode }).IsUnique().HasFilter(\"[IsDeleted] = 0\")");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore/EntityFrameworkCore/TicketingDbContextModelCreatingExtensions.cs"))
            .ShouldContain("b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique().HasFilter(\"[IsDeleted] = 0\")");

        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.LiveChat.MongoDB/MongoDB/LiveChatMongoDbContextExtensions.cs"))
            .ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB/MongoDB/TicketingMongoDbContextExtensions.cs"))
            .ShouldContain("Name = \"IX_Ticket_TenantId_Number\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB/MongoDB/ITicketingMongoDbContext.cs"))
            .ShouldContain("IMongoCollection<TicketFinanceEventReceipt> TicketFinanceEventReceipts");
    }

    [Fact]
    public void Project_limit_and_rag_source_use_localized_error_codes()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.Application/Projects/HelpDeskProjectAppService.cs"))
            .ShouldContain("HelpDeskErrorCodes.MaxProjectsReached");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Application/AI/HelpDeskRagProjectCatalogIntegrationService.cs"))
            .ShouldContain("KnowledgeBaseErrorCodes.UnsupportedRagSource");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Application/AI/HelpDeskRagProjectCatalogIntegrationService.cs"))
            .ShouldContain("KnowledgeBaseErrorCodes.HooshvareRequired");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.Ticketing.Application/Intake/TicketIntakeAppService.cs"))
            .ShouldContain("[RemoteService(IsEnabled = false)]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.Ticketing.Application/Ai/TicketKbDraftAppService.cs"))
            .ShouldContain("[RemoteService(IsEnabled = false)]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Application/Feedback/KBArticleFeedbackAppService.cs"))
            .ShouldContain("KnowledgeBasePublicVisibility.IsArticlePubliclyVisible");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.Ticketing.Application/Files/TicketFileAppService.cs"))
            .ShouldContain("RequireOwningTicketAsync");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Application/Files/KBFileAppService.cs"))
            .ShouldContain("RequireOwningArticleAsync");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Application/Files/KBFileImportService.cs"))
            .ShouldContain("EnsureImportFileAsync");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.Ticketing.Domain/Repositories/ITicketRepository.cs"))
            .ShouldContain("FindByCommentIdAsync");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB/Repositories/MongoTicketRepository.cs"))
            .ShouldContain("!ticket.IsDeleted");
        File.ReadAllText(Find("SufiChain.SufiPlatform.HelpDesk.slnx"))
            .ShouldNotContain("DemoHost");
        File.ReadAllText(Find("SufiChain.SufiPlatform.HelpDesk.slnx"))
            .ShouldContain("HelpDesk.Ticketing.Application.Tests");
    }

    [Fact]
    public void Missing_locale_keys_are_present_in_every_culture()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            using var helpDesk = JsonDocument.Parse(File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.Domain.Shared/Localization/HelpDesk/" + culture + ".json")));
            var texts = helpDesk.RootElement.GetProperty("texts");
            texts.TryGetProperty("HelpDesk:ProjectKey", out _).ShouldBeTrue();
            texts.TryGetProperty("SufiChain.SufiPlatform.HelpDesk:MaxProjectsReached", out _).ShouldBeTrue();
            texts.TryGetProperty("SufiChain.SufiPlatform.HelpDesk:InvalidLanguageCode", out _).ShouldBeTrue();

            using var knowledgeBase = JsonDocument.Parse(File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Domain.Shared/Localization/KnowledgeBase/" + culture + ".json")));
            var kb = knowledgeBase.RootElement.GetProperty("texts");
            kb.TryGetProperty("KnowledgeBase:ArticleAttachmentNotFound", out _).ShouldBeTrue();
            kb.TryGetProperty("KnowledgeBase:ArticleVersionNotFound", out _).ShouldBeTrue();
            kb.TryGetProperty("KnowledgeBase:ProjectLanguageNotFound", out _).ShouldBeTrue();
            kb.TryGetProperty("KnowledgeBase:ArticleContentNotFound", out _).ShouldBeTrue();
            kb.TryGetProperty("SufiChain.SufiPlatform.HelpDesk.KnowledgeBase:UnsupportedRagSource", out _).ShouldBeTrue();
            kb.TryGetProperty("SufiChain.SufiPlatform.HelpDesk.KnowledgeBase:HooshvareRequired", out _).ShouldBeTrue();

            using var ticketing = JsonDocument.Parse(File.ReadAllText(Find(
                "SufiChain.SufiPlatform.HelpDesk.Ticketing.Domain.Shared/Localization/Ticketing/" + culture + ".json")));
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
            "SufiChain.SufiPlatform.HelpDesk.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.HelpDesk.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.HelpDesk.Application.Contracts/FodyWeavers.xml",
            "SufiChain.SufiPlatform.HelpDesk.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.HelpDesk.EntityFrameworkCore/FodyWeavers.xml",
            "SufiChain.SufiPlatform.HelpDesk.MongoDB/FodyWeavers.xml",
            "SufiChain.SufiPlatform.HelpDesk.Blazor/FodyWeavers.xml",
            "SufiChain.SufiPlatform.HelpDesk.Ticketing.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.HelpDesk.LiveChat.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Application/FodyWeavers.xml"
        })
        {
            File.ReadAllText(Find(relative))
                .ShouldContain("ContinueOnCapturedContext=\"false\"");
        }

        File.ReadAllText(FindTest("SufiChain.SufiPlatform.HelpDesk.Ticketing.Application.Tests/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(FindTest("SufiChain.SufiPlatform.HelpDesk.Tests/PlatformHooshvareResolverTests.cs"))
            .ShouldContain("new HooshvareAvailabilityChecker(featureChecker)");
        File.ReadAllText(FindTest("SufiChain.SufiPlatform.HelpDesk.Tests/PlatformHooshvareResolverTests.cs"))
            .ShouldContain("using SufiChain.SufiPlatform.Features;");
    }

    private static string FindTest(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, "test/helpdesk", relative);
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
            var path = Path.Combine(dir.FullName, "modules/helpdesk/src", relative);
            if (File.Exists(path))
            {
                return path;
            }

            var slnx = Path.Combine(dir.FullName, "modules/helpdesk", relative);
            if (File.Exists(slnx))
            {
                return slnx;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
