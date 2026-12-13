using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.RAG;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Ai;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Hooshvare;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

/// <summary>
/// #341: internal KB articles are indexed, staff purposes may retrieve them, and every other
/// purpose (including unknown or unset ones) only ever gets public articles.
/// </summary>
public class KnowledgeBaseAudienceRagTests
{
    private const string Workspace = "helpdesk-kb";
    private static readonly Guid ProjectId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public async Task Internal_published_articles_are_indexed_and_private_ones_are_not()
    {
        var project = new HelpDeskProject(ProjectId, "Project A", "project-a");
        project.SetIsKnowledgeBasePublic(true);
        var publicArticle = Published("Public guide", ArticleVisibility.Public);
        var internalArticle = Published("Internal runbook", ArticleVisibility.Internal);
        var privateArticle = Published("Private note", ArticleVisibility.Private);

        var projects = Substitute.For<IHelpDeskProjectRepository>();
        projects.GetActiveListAsync(Arg.Any<CancellationToken>()).Returns([project]);
        var articles = Substitute.For<IKBArticleRepository>();
        articles.GetPublishedListAsync(Arg.Any<Guid>(), Arg.Any<string?>(), Arg.Any<Guid?>(), true, Arg.Any<CancellationToken>())
            .Returns([publicArticle, internalArticle, privateArticle]);
        articles.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => new[] { publicArticle, internalArticle, privateArticle }
                .FirstOrDefault(a => a.Id == call.ArgAt<Guid>(0)));
        projects.FindAsync(ProjectId, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(project);

        var source = new KBArticleDocumentSource(
            projects,
            articles,
            Microsoft.Extensions.Options.Options.Create(new KnowledgeBaseRagOptions()));
        var chunks = await source.SearchAsync();

        chunks.Count.ShouldBe(2);
        chunks.Single(c => c.Content.Contains("Internal runbook", StringComparison.Ordinal))
            .Metadata["visibility"].ShouldBe(ArticleVisibility.Internal.ToString());
        chunks.ShouldNotContain(c => c.Content.Contains("Private note", StringComparison.Ordinal));
        (await source.GetByIdAsync(internalArticle.Id.ToString("D"))).ShouldNotBeNull();
        (await source.GetByIdAsync(privateArticle.Id.ToString("D"))).ShouldBeNull();
    }

    [Theory]
    [InlineData(PlatformHooshvareKeys.HelpDeskAgentReply)]
    [InlineData(PlatformHooshvareKeys.HelpDeskTicketTriage)]
    [InlineData(PlatformHooshvareKeys.HelpDeskKbDraft)]
    [InlineData(PlatformHooshvareKeys.HelpDeskKbArticleEditor)]
    [InlineData(PlatformHooshvareKeys.ChatOperatorReply)]
    public async Task Staff_purposes_can_retrieve_internal_articles(string hooshvareKey)
    {
        var (service, requests) = CreateService([new HelpDeskKnowledgeBaseAudienceRagFilter()]);

        var result = await service.RetrieveAsync(Request(hooshvareKey));

        requests.ShouldNotBeEmpty();
        requests.ShouldAllBe(r => !r.MetadataFilters.ContainsKey("visibility"));
        result.Chunks.ShouldContain(c => c.Content == "Internal runbook");
        result.Chunks.ShouldContain(c => c.Content == "Public guide");
    }

    [Theory]
    [InlineData(PlatformHooshvareKeys.ChatPublicAssistant)]
    [InlineData("SufiHelpDesk:VisitorSupport")]
    [InlineData("SufiCMS:Writer")]
    [InlineData("Some:UnknownPurpose")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Customer_facing_and_unknown_purposes_never_get_internal_articles(string? hooshvareKey)
    {
        var (service, requests) = CreateService([new HelpDeskKnowledgeBaseAudienceRagFilter()]);

        var result = await service.RetrieveAsync(Request(hooshvareKey));

        requests.ShouldNotBeEmpty();
        requests.ShouldAllBe(r => r.MetadataFilters["visibility"] == ArticleVisibility.Public.ToString());
        result.Chunks.ShouldNotBeEmpty();
        result.Chunks.ShouldAllBe(c => c.Content == "Public guide");
    }

    [Fact]
    public async Task A_configured_internal_filter_cannot_widen_a_customer_facing_purpose()
    {
        var (service, requests) = CreateService([new HelpDeskKnowledgeBaseAudienceRagFilter()]);

        var result = await service.RetrieveAsync(Request(
            PlatformHooshvareKeys.ChatPublicAssistant,
            new Dictionary<string, string> { ["visibility"] = ArticleVisibility.Internal.ToString() }));

        requests.ShouldAllBe(r => r.MetadataFilters["visibility"] == ArticleVisibility.Public.ToString());
        result.Chunks.ShouldNotContain(c => c.Content == "Internal runbook");
    }

    [Fact]
    public async Task Visitor_support_stays_public_only_with_both_filters_registered()
    {
        var (service, _) = CreateService(
        [
            new VisitorAssistantPublicKnowledgeBaseRagFilter(),
            new HelpDeskKnowledgeBaseAudienceRagFilter()
        ]);

        var result = await service.RetrieveAsync(Request(HelpDeskVisitorSupportHooshvareKeys.Key, resolvedProjectId: ProjectId));

        result.Chunks.ShouldNotBeEmpty();
        result.Chunks.ShouldAllBe(c => c.Content == "Public guide");
    }

    [Fact]
    public async Task A_private_knowledge_library_source_is_not_touched()
    {
        var filter = new HelpDeskKnowledgeBaseAudienceRagFilter();
        var filters = new Dictionary<string, string>();
        var request = Request("Some:UnknownPurpose");
        request.Options.RagSourceName = "Hooshvare.Library";

        filter.Contribute(request, filters);

        filters.ShouldNotContainKey("visibility");
        await Task.CompletedTask;
    }

    [Fact]
    public async Task A_cms_hooshvare_without_a_source_retrieves_exactly_as_before()
    {
        var (baseline, baselineRequests) = CreateService([]);
        var (filtered, filteredRequests) = CreateService([new HelpDeskKnowledgeBaseAudienceRagFilter()]);

        var before = await baseline.RetrieveAsync(Request(PlatformHooshvareKeys.CMSWriter, ragSourceName: null));
        var after = await filtered.RetrieveAsync(Request(PlatformHooshvareKeys.CMSWriter, ragSourceName: null));

        filteredRequests.ShouldAllBe(r => !r.MetadataFilters.ContainsKey("visibility"));
        filteredRequests.Select(r => string.Join(";", r.MetadataFilters.OrderBy(f => f.Key).Select(f => $"{f.Key}={f.Value}")))
            .ShouldBe(baselineRequests.Select(r => string.Join(";", r.MetadataFilters.OrderBy(f => f.Key).Select(f => $"{f.Key}={f.Value}"))));
        after.Chunks.Select(c => c.Content).ShouldBe(before.Chunks.Select(c => c.Content));
        after.Chunks.ShouldContain(c => c.Content == "Internal runbook");
    }

    [Theory]
    [InlineData("SufiHelpDesk:VisitorSupport")]
    [InlineData("SufiHelpDesk:SomeFuturePublicWidget")]
    public async Task A_helpdesk_hooshvare_without_a_source_still_fails_closed_to_public(string hooshvareKey)
    {
        var (service, requests) = CreateService([new HelpDeskKnowledgeBaseAudienceRagFilter()]);

        var result = await service.RetrieveAsync(Request(hooshvareKey, ragSourceName: null));

        requests.ShouldAllBe(r => r.MetadataFilters["visibility"] == ArticleVisibility.Public.ToString());
        result.Chunks.ShouldAllBe(c => c.Content == "Public guide");
    }

    private static (HooshvareRagRetrievalService Service, List<SufiAIRagSearchRequest> Requests) CreateService(
        IEnumerable<IHooshvareRagMetadataContributor> contributors)
    {
        var store = new List<SufiAIDocumentChunk>
        {
            Chunk(Guid.Parse("11111111-1111-1111-1111-111111111111"), "Public guide", ArticleVisibility.Public),
            Chunk(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Internal runbook", ArticleVisibility.Internal)
        };

        var requests = new List<SufiAIRagSearchRequest>();
        var rag = Substitute.For<ISufiAIRagService>();
        rag.SearchAsync(Arg.Any<SufiAIRagSearchRequest>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var request = call.Arg<SufiAIRagSearchRequest>();
                requests.Add(request);
                return new SufiAIRagSearchResult
                {
                    Chunks = store.Where(chunk => Matches(chunk, request.MetadataFilters)).ToList()
                };
            });

        var circuit = Substitute.For<IHooshvareRagCircuitStore>();
        circuit.IsOpenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);

        var service = new HooshvareRagRetrievalService(
            rag,
            Substitute.For<IHooshvareRagSearchPlanner>(),
            circuit,
            Substitute.For<IHooshvareTurnProgressReporter>(),
            Substitute.For<ILogger<HooshvareRagRetrievalService>>(),
            contributors);
        return (service, requests);
    }

    private static HooshvareRagRetrievalRequest Request(
        string? hooshvareKey,
        Dictionary<string, string>? configuredFilters = null,
        Guid? resolvedProjectId = null,
        string? ragSourceName = KBArticleDocumentSource.Name)
    {
        return new HooshvareRagRetrievalRequest
        {
            HooshvareId = Guid.NewGuid(),
            HooshvareKey = hooshvareKey,
            ResolvedProjectId = resolvedProjectId,
            Input = new HooshvareRuntimeRequestDto
            {
                HooshvareId = Guid.NewGuid(),
                Message = "How do I reset a password?"
            },
            Options = new HooshvareRuntimeOptions
            {
                UseRag = true,
                RagSourceName = ragSourceName,
                RagFilterByProjectId = false,
                RagMetadataFilters = configuredFilters ?? new Dictionary<string, string>()
            },
            ChatWorkspaceName = Workspace,
            RagWorkspaceName = Workspace,
            SearchKbDecision = true
        };
    }

    private static KBArticle Published(string title, ArticleVisibility visibility)
    {
        var article = new KBArticle(Guid.NewGuid(), ProjectId, Guid.NewGuid());
        article.AddTranslation(Guid.NewGuid(), "en", title, title.Replace(' ', '-').ToLowerInvariant(), title);
        article.SetVisibility(visibility);
        article.Publish(DateTime.UtcNow);
        return article;
    }

    private static SufiAIDocumentChunk Chunk(Guid articleId, string content, ArticleVisibility visibility)
    {
        return new SufiAIDocumentChunk
        {
            Id = articleId.ToString("D"),
            SourceName = KBArticleDocumentSource.Name,
            SourceId = articleId.ToString("D"),
            Content = content,
            Metadata = new Dictionary<string, object>
            {
                ["articleId"] = articleId.ToString("D"),
                ["projectId"] = ProjectId.ToString("D"),
                ["visibility"] = visibility.ToString(),
                ["status"] = ArticleStatus.Published.ToString(),
                [HelpDeskConsts.KnowledgeBasePublicMetadataKey] = "true"
            }
        };
    }

    private static bool Matches(SufiAIDocumentChunk chunk, IReadOnlyDictionary<string, string> filters)
    {
        foreach (var filter in filters)
        {
            if (string.IsNullOrWhiteSpace(filter.Key) || string.IsNullOrWhiteSpace(filter.Value))
            {
                continue;
            }

            var match = chunk.Metadata.FirstOrDefault(pair =>
                string.Equals(pair.Key, filter.Key, StringComparison.OrdinalIgnoreCase));
            if (match.Key == null ||
                !string.Equals(Convert.ToString(match.Value), filter.Value, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }
}
