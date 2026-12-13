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

public class VisitorAssistantProjectScopeTests
{
    private const string SharedWorkspace = "shared-helpdesk";

    [Fact]
    public async Task Project_A_assistant_does_not_retrieve_project_B_articles_from_a_shared_workspace()
    {
        var projectA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var projectB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var articleA = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var internalA = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var hiddenCatalogA = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var articleB = Guid.Parse("44444444-4444-4444-4444-444444444444");

        var store = new List<SufiAIDocumentChunk>
        {
            Chunk(projectA, articleA, "Project A visitor guide", ArticleVisibility.Public, knowledgeBasePublic: "true"),
            Chunk(projectA, internalA, "Project A internal note", ArticleVisibility.Internal, knowledgeBasePublic: "true"),
            Chunk(projectA, hiddenCatalogA, "Project A private catalog", ArticleVisibility.Public, knowledgeBasePublic: "false"),
            Chunk(projectB, articleB, "Project B secret guide", ArticleVisibility.Public, knowledgeBasePublic: "true")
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
            [new VisitorAssistantPublicKnowledgeBaseRagFilter()]);

        var result = await service.RetrieveAsync(new HooshvareRagRetrievalRequest
        {
            HooshvareId = Guid.NewGuid(),
            HooshvareKey = HelpDeskVisitorSupportHooshvareKeys.Key,
            Input = new HooshvareRuntimeRequestDto
            {
                HooshvareId = Guid.NewGuid(),
                Message = "How do I reset my password?",
                MetadataJson = HooshvareRequestContextMetadata.Merge(
                    null,
                    new Dictionary<string, string>
                    {
                        [HelpDeskVisitorSupportHooshvareKeys.Context.ProjectId] = projectA.ToString("D")
                    })
            },
            Options = new HooshvareRuntimeOptions
            {
                UseRag = true,
                RagSourceName = KBArticleDocumentSource.Name,
                RagFilterByProjectId = false
            },
            ChatWorkspaceName = SharedWorkspace,
            RagWorkspaceName = SharedWorkspace,
            ResolvedProjectId = null,
            SearchKbDecision = true
        });

        requests.ShouldNotBeEmpty();
        requests.ShouldAllBe(request =>
            request.WorkspaceName == SharedWorkspace &&
            request.MetadataFilters[HelpDeskVisitorAssistantQuoting.ProjectIdMetadataKey] == projectA.ToString("D") &&
            request.MetadataFilters["visibility"] == ArticleVisibility.Public.ToString() &&
            request.MetadataFilters["status"] == ArticleStatus.Published.ToString() &&
            request.MetadataFilters[HelpDeskConsts.KnowledgeBasePublicMetadataKey] == "true");

        var quoted = result.Chunks.Single();
        quoted.Content.ShouldBe("Project A visitor guide");
        quoted.Content.ShouldNotContain("Project B");
    }

    [Fact]
    public async Task Resolved_project_wins_over_a_metadata_project_from_another_inbox()
    {
        var projectA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var projectB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        SufiAIRagSearchRequest? captured = null;
        var rag = Substitute.For<ISufiAIRagService>();
        rag.SearchAsync(Arg.Any<SufiAIRagSearchRequest>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                captured = call.Arg<SufiAIRagSearchRequest>();
                return new SufiAIRagSearchResult();
            });

        var circuit = Substitute.For<IHooshvareRagCircuitStore>();
        circuit.IsOpenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        var service = new HooshvareRagRetrievalService(
            rag,
            Substitute.For<IHooshvareRagSearchPlanner>(),
            circuit,
            Substitute.For<IHooshvareTurnProgressReporter>(),
            Substitute.For<ILogger<HooshvareRagRetrievalService>>(),
            [new VisitorAssistantPublicKnowledgeBaseRagFilter()]);

        await service.RetrieveAsync(new HooshvareRagRetrievalRequest
        {
            HooshvareId = Guid.NewGuid(),
            HooshvareKey = HelpDeskVisitorSupportHooshvareKeys.Key,
            ResolvedProjectId = projectA,
            Input = new HooshvareRuntimeRequestDto
            {
                HooshvareId = Guid.NewGuid(),
                Message = "Question",
                MetadataJson = HooshvareRequestContextMetadata.Merge(
                    null,
                    new Dictionary<string, string>
                    {
                        [HelpDeskVisitorSupportHooshvareKeys.Context.ProjectId] = projectB.ToString("D")
                    })
            },
            Options = new HooshvareRuntimeOptions
            {
                UseRag = true,
                RagSourceName = KBArticleDocumentSource.Name,
                RagFilterByProjectId = false
            },
            ChatWorkspaceName = SharedWorkspace,
            RagWorkspaceName = SharedWorkspace,
            SearchKbDecision = true
        });

        captured.ShouldNotBeNull();
        captured.MetadataFilters[HelpDeskVisitorAssistantQuoting.ProjectIdMetadataKey].ShouldBe(projectA.ToString("D"));
    }

    [Fact]
    public async Task Indexed_chunks_carry_the_article_project_id()
    {
        var projectA = new HelpDeskProject(Guid.NewGuid(), "Project A", "project-a");
        var projectB = new HelpDeskProject(Guid.NewGuid(), "Project B", "project-b");
        projectA.SetIsKnowledgeBasePublic(true);
        projectB.SetIsKnowledgeBasePublic(true);
        var articleA = Published(projectA.Id, "Guide A");
        var articleB = Published(projectB.Id, "Guide B");

        var projects = Substitute.For<IHelpDeskProjectRepository>();
        projects.GetActiveListAsync(Arg.Any<CancellationToken>())
            .Returns([projectA, projectB]);

        var articles = Substitute.For<IKBArticleRepository>();
        articles.GetPublishedListAsync(
                Arg.Any<Guid>(),
                Arg.Any<string?>(),
                Arg.Any<Guid?>(),
                true,
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var projectId = call.ArgAt<Guid>(0);
                return new List<KBArticle> { projectId == projectA.Id ? articleA : articleB };
            });

        var source = new KBArticleDocumentSource(
            projects,
            articles,
            Microsoft.Extensions.Options.Options.Create(new KnowledgeBaseRagOptions()));
        var chunks = await source.SearchAsync();

        chunks.Count.ShouldBe(2);
        chunks.Single(chunk => chunk.Content.Contains("Guide A", StringComparison.Ordinal))
            .Metadata["projectId"].ShouldBe(projectA.Id.ToString("D"));
        chunks.Single(chunk => chunk.Content.Contains("Guide B", StringComparison.Ordinal))
            .Metadata["projectId"].ShouldBe(projectB.Id.ToString("D"));
    }

    private static SufiAIDocumentChunk Chunk(
        Guid projectId,
        Guid articleId,
        string content,
        ArticleVisibility visibility,
        string knowledgeBasePublic)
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
                ["projectId"] = projectId.ToString("D"),
                ["visibility"] = visibility.ToString(),
                ["status"] = ArticleStatus.Published.ToString(),
                [HelpDeskConsts.KnowledgeBasePublicMetadataKey] = knowledgeBasePublic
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

    private static KBArticle Published(Guid projectId, string title)
    {
        var article = new KBArticle(Guid.NewGuid(), projectId, Guid.NewGuid());
        article.AddTranslation(Guid.NewGuid(), "en", title, title.Replace(' ', '-').ToLowerInvariant(), title);
        article.Publish(DateTime.UtcNow);
        return article;
    }
}
