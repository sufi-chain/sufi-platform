using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.RAG;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Hooshvare;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

/// <summary>
/// sufi-chain#549: the audience filters existed and were correct, but ABP exposed them only as themselves,
/// so the retrieval service resolved an empty contributor list and never applied a visibility filter. These
/// tests resolve the contributors from a container built by ABP's own conventional registration, which is
/// the coverage that was missing when the leak shipped.
/// </summary>
public class KnowledgeBaseVisibilityWiringTests
{
    private static readonly Guid ArticleId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid InternalArticleId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public void Conventional_registration_exposes_both_audience_filters_under_the_contributor_interface()
    {
        using var provider = BuildServices().BuildServiceProvider();

        var contributors = provider.GetServices<IHooshvareRagMetadataContributor>().ToList();

        contributors.ShouldContain(contributor => contributor is HelpDeskKnowledgeBaseAudienceRagFilter);
        contributors.ShouldContain(contributor => contributor is VisitorAssistantPublicKnowledgeBaseRagFilter);
    }

    [Fact]
    public void The_hooshvare_module_installs_the_exposure_hook_before_registration()
    {
        var module = ReadModule(
            "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Application/SufiAIHooshvareApplicationModule.cs");
        var exposure = ReadModule(
            "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Application/Hooshvare/HooshvareRagMetadataContributorExposure.cs");

        module.ShouldContain(
            "context.Services.OnExposing(HooshvareRagMetadataContributorExposure.Expose);",
            Case.Sensitive);
        exposure.ShouldContain(
            "typeof(IHooshvareRagMetadataContributor).IsAssignableFrom(context.ImplementationType)",
            Case.Sensitive);
        exposure.ShouldContain(
            "new ServiceIdentifier(typeof(IHooshvareRagMetadataContributor))",
            Case.Sensitive);
    }

    [Fact]
    public async Task A_visitor_turn_retrieved_through_the_container_never_gets_an_internal_article()
    {
        using var provider = BuildServices().BuildServiceProvider();
        var (service, requests) = CreateService(
            provider.GetServices<IHooshvareRagMetadataContributor>());

        var result = await service.RetrieveAsync(Request(HelpDeskVisitorSupportHooshvareKeys.Key));

        requests.ShouldNotBeEmpty();
        requests.ShouldAllBe(request =>
            request.MetadataFilters[HooshvareRagMetadataFilters.Visibility] ==
            HooshvareRagMetadataFilters.PublicVisibility);
        result.Chunks.ShouldNotBeEmpty();
        result.Chunks.ShouldAllBe(chunk => chunk.Id == ArticleId.ToString("D"));
    }

    [Theory]
    [InlineData(PlatformHooshvareKeys.HelpDeskAgentReply)]
    [InlineData(PlatformHooshvareKeys.HelpDeskKbDraft)]
    [InlineData(PlatformHooshvareKeys.ChatOperatorReply)]
    public async Task A_staff_turn_retrieved_through_the_container_still_gets_internal_articles(string key)
    {
        using var provider = BuildServices().BuildServiceProvider();
        var (service, requests) = CreateService(
            provider.GetServices<IHooshvareRagMetadataContributor>());

        var result = await service.RetrieveAsync(Request(key));

        requests.ShouldAllBe(request => !request.MetadataFilters.ContainsKey(HooshvareRagMetadataFilters.Visibility));
        result.Chunks.ShouldContain(chunk => chunk.Id == InternalArticleId.ToString("D"));
    }

    [Fact]
    public async Task An_article_switched_from_public_to_internal_stops_coming_back_for_the_visitor()
    {
        using var provider = BuildServices().BuildServiceProvider();
        var store = new List<SufiAIDocumentChunk>
        {
            Chunk(ArticleId, "Public guide", ArticleVisibility.Public),
            Chunk(InternalArticleId, "Internal note", ArticleVisibility.Public)
        };
        var (service, _) = CreateService(provider.GetServices<IHooshvareRagMetadataContributor>(), store);
        var request = Request(HelpDeskVisitorSupportHooshvareKeys.Key);

        var before = await service.RetrieveAsync(request);
        before.Chunks.Count.ShouldBe(2);

        // Visibility is query-time metadata on the indexed chunk, so a filter alone stops the article.
        store.Single(chunk => chunk.Id == InternalArticleId.ToString("D"))
            .Metadata[HooshvareRagMetadataFilters.Visibility] = ArticleVisibility.Internal.ToString();

        var after = await service.RetrieveAsync(request);

        after.Chunks.ShouldContain(chunk => chunk.Id == ArticleId.ToString("D"));
        after.Chunks.ShouldNotContain(chunk => chunk.Id == InternalArticleId.ToString("D"));
    }

    [Theory]
    [InlineData(HelpDeskVisitorSupportHooshvareKeys.Key)]
    [InlineData("SufiWorks:SomeFuturePublicWidget")]
    [InlineData("Some:UnknownPurpose")]
    [InlineData(null)]
    public async Task A_missing_or_misregistered_filter_still_fails_closed_to_public(string? key)
    {
        // No contributors resolved at all: this is exactly the state that shipped the leak.
        var store = new List<SufiAIDocumentChunk>
        {
            Chunk(ArticleId, "Public guide", ArticleVisibility.Public),
            Chunk(InternalArticleId, "Internal note", ArticleVisibility.Internal)
        };
        var (service, requests) = CreateService([], store);

        var result = await service.RetrieveAsync(Request(key));

        requests.ShouldNotBeEmpty();
        requests.ShouldAllBe(request =>
            request.MetadataFilters[HooshvareRagMetadataFilters.Visibility] ==
            HooshvareRagMetadataFilters.PublicVisibility);
        result.Chunks.ShouldAllBe(chunk => chunk.Id == ArticleId.ToString("D"));
    }

    [Fact]
    public async Task The_fail_closed_default_does_not_touch_a_non_knowledge_base_source()
    {
        var (service, requests) = CreateService([], []);

        await service.RetrieveAsync(Request("Some:UnknownPurpose", ragSourceName: "Hooshvare.Library"));

        requests.ShouldAllBe(request => !request.MetadataFilters.ContainsKey(HooshvareRagMetadataFilters.Visibility));
    }

    private static IServiceCollection BuildServices()
    {
        var services = new ServiceCollection();

        // The same hook SufiAIHooshvareApplicationModule installs in PreConfigureServices.
        services.OnExposing(HooshvareRagMetadataContributorExposure.Expose);
        services.AddAssemblyOf<HelpDeskKnowledgeBaseAudienceRagFilter>();
        services.AddAssemblyOf<VisitorAssistantPublicKnowledgeBaseRagFilter>();
        return services;
    }

    private static (HooshvareRagRetrievalService Service, List<SufiAIRagSearchRequest> Requests) CreateService(
        IEnumerable<IHooshvareRagMetadataContributor> contributors,
        List<SufiAIDocumentChunk>? store = null)
    {
        store ??=
        [
            Chunk(ArticleId, "Public guide", ArticleVisibility.Public),
            Chunk(InternalArticleId, "Internal note", ArticleVisibility.Internal)
        ];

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
            contributors.ToList());
        return (service, requests);
    }

    private static HooshvareRagRetrievalRequest Request(string? hooshvareKey, string? ragSourceName = KBArticleDocumentSource.Name)
    {
        return new HooshvareRagRetrievalRequest
        {
            HooshvareId = Guid.NewGuid(),
            HooshvareKey = hooshvareKey,
            Input = new HooshvareRuntimeRequestDto
            {
                HooshvareId = Guid.NewGuid(),
                Message = "How do I reset a password?"
            },
            Options = new HooshvareRuntimeOptions
            {
                UseRag = true,
                RagSourceName = ragSourceName,
                RagFilterByProjectId = false
            },
            ChatWorkspaceName = "helpdesk-kb",
            RagWorkspaceName = "helpdesk-kb",
            SearchKbDecision = true
        };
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
                [HooshvareRagMetadataFilters.Visibility] = visibility.ToString(),
                ["status"] = ArticleStatus.Published.ToString(),
                // The visitor filter also scopes by project (no project resolved here) and the public switch.
                [SufiChain.SufiPlatform.SufiWorks.Projects.HelpDeskVisitorAssistantQuoting.ProjectIdMetadataKey] = Guid.Empty.ToString("D"),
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

    private static string ReadModule(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
