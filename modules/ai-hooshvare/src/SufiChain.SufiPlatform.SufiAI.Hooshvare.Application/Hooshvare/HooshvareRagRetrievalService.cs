using System.Linq;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Workspaces;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;

using Volo.Abp;

using Volo.Abp.DependencyInjection;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public sealed class HooshvareRagRetrievalRequest

{

    public Guid HooshvareId { get; init; }



    public required HooshvareRuntimeRequestDto Input { get; init; }



    public required HooshvareRuntimeOptions Options { get; init; }



    public required string ChatWorkspaceName { get; init; }



    public required string RagWorkspaceName { get; init; }



    public Guid? ResolvedProjectId { get; init; }

    public string? HooshvareKey { get; init; }

    public bool? SearchKbDecision { get; init; }

}



public sealed class HooshvareRagRetrievalResult

{

    public List<SufiAIDocumentChunk> Chunks { get; set; } = [];



    public HooshvareRagSearchDiagnosticsDto Diagnostics { get; set; } = new();



    public string? UnavailableNotice { get; set; }



    public string? Memory { get; set; }



    public bool MemoryChanged { get; set; }

}



public class HooshvareRagRetrievalService : ITransientDependency

{

    private readonly ISufiAIRagService _ragService;

    private readonly IHooshvareRagSearchPlanner _planner;

    private readonly IHooshvareRagCircuitStore _circuit;

    private readonly IHooshvareTurnProgressReporter _progressReporter;

    private readonly ILogger<HooshvareRagRetrievalService> _logger;

    private readonly IEnumerable<IHooshvareRagMetadataContributor> _metadataContributors;



    public HooshvareRagRetrievalService(

        ISufiAIRagService ragService,

        IHooshvareRagSearchPlanner planner,

        IHooshvareRagCircuitStore circuit,

        IHooshvareTurnProgressReporter progressReporter,

        ILogger<HooshvareRagRetrievalService> logger,

        IEnumerable<IHooshvareRagMetadataContributor>? metadataContributors = null)

    {

        _ragService = ragService;

        _planner = planner;

        _circuit = circuit;

        _progressReporter = progressReporter;

        _logger = logger;

        _metadataContributors = metadataContributors ?? Array.Empty<IHooshvareRagMetadataContributor>();

    }



    public virtual async Task<HooshvareRagRetrievalResult> RetrieveAsync(

        HooshvareRagRetrievalRequest request,

        CancellationToken cancellationToken = default)

    {

        var result = new HooshvareRagRetrievalResult

        {

            Memory = request.Input.SessionSummary

        };

        var diagnostics = result.Diagnostics;

        var workspaceName = string.IsNullOrWhiteSpace(request.RagWorkspaceName)

            ? request.ChatWorkspaceName

            : request.RagWorkspaceName;



        if (await _circuit.IsOpenAsync(workspaceName, cancellationToken))

        {

            diagnostics.Outcome = HooshvareRagSearchOutcome.SkippedCircuitOpen;

            result.UnavailableNotice = BuildUnavailableNotice(request);
            _logger.LogInformation(

                "Hooshvare RAG search skipped because the knowledge-base circuit is open. HooshvareId={HooshvareId}, RagWorkspaceName={RagWorkspaceName}",

                request.HooshvareId,

                workspaceName);

            return result;

        }



        HooshvareRagPlannerDecision decision;
        if (request.SearchKbDecision.HasValue)
        {
            decision = new HooshvareRagPlannerDecision
            {
                SearchKb = request.SearchKbDecision.Value,
                Memory = request.Input.SessionSummary,
                Succeeded = true
            };
        }
        else
        {
            try
            {
                decision = await _planner.DecideAsync(
                    new HooshvareRagPlannerRequest
                    {
                        Input = request.Input,
                        ChatWorkspaceName = request.ChatWorkspaceName,
                        ModelConfigurationId = request.Input.ModelConfigurationId,
                        PriorMemory = request.Input.SessionSummary
                    },
                    cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                await MarkRetrievalUnavailableAsync(result, diagnostics, request, workspaceName, exception, cancellationToken);
                return result;
            }
        }



        ApplyMemory(result, request.Input.SessionSummary, decision.Memory);



        if (decision.InvalidPlan)

        {

            diagnostics.ReasonCode = HooshvareRagReasonCodes.PlannerPlanInvalid;

            _logger.LogWarning(

                "Hooshvare RAG planner plan was invalid; searching the current message at top K. HooshvareId={HooshvareId}",

                request.HooshvareId);

        }

        else if (!decision.SearchKb)

        {

            diagnostics.Outcome = HooshvareRagSearchOutcome.SkippedByPlanner;

            _logger.LogInformation(

                "Hooshvare RAG search skipped by planner. HooshvareId={HooshvareId}, PlannerSucceeded={PlannerSucceeded}",

                request.HooshvareId,

                decision.Succeeded);

            return result;

        }



        await _progressReporter.ReportAsync(new HooshvareTurnProgressDto

        {

            Stage = HooshvareTurnProgressStages.SearchingKb,

            Status = HooshvareTurnProgressStatuses.Started

        }, cancellationToken);



        try

        {

            var searchRequest = BuildSearchRequest(request, decision.Query);

            diagnostics.AttemptCount = 1;

            diagnostics.QueryMode = decision.InvalidPlan

                ? HooshvareRagQueryMode.Fallback

                : HasPlannerQuery(decision.Query, request.Input.Message)

                    ? HooshvareRagQueryMode.Planned

                    : HooshvareRagQueryMode.Raw;

            cancellationToken.ThrowIfCancellationRequested();

            var ragResult = await _ragService.SearchAsync(searchRequest, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            var chunks = ragResult.Chunks ?? [];



            if (chunks.Count == 0)

            {

                var contextualQuery = HooshvareRagFollowUpQueryBuilder.TryBuild(request.Input);

                if (contextualQuery != null)

                {

                    searchRequest = BuildSearchRequest(request, contextualQuery);

                    diagnostics.QueryMode = HooshvareRagQueryMode.ContextualRetry;

                    diagnostics.AttemptCount = 2;

                    cancellationToken.ThrowIfCancellationRequested();

                    ragResult = await _ragService.SearchAsync(searchRequest, cancellationToken);

                    cancellationToken.ThrowIfCancellationRequested();

                    chunks = ragResult.Chunks ?? [];

                }

            }



            result.Chunks = await ExpandHitArticlesAsync(searchRequest, request.Options, chunks, cancellationToken);

            diagnostics.Outcome = result.Chunks.Count > 0

                ? HooshvareRagSearchOutcome.Retrieved

                : HooshvareRagSearchOutcome.NoMatches;



            await _progressReporter.ReportAsync(new HooshvareTurnProgressDto

            {

                Stage = HooshvareTurnProgressStages.SearchingKb,

                Status = HooshvareTurnProgressStatuses.Succeeded,

                Detail = result.Chunks.Count.ToString()

            }, cancellationToken);

        }

        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)

        {

            throw;

        }

        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)

        {

            await MarkRetrievalUnavailableAsync(result, diagnostics, request, workspaceName, exception, cancellationToken);

        }



        return result;

    }



    private async Task MarkRetrievalUnavailableAsync(
        HooshvareRagRetrievalResult result,
        HooshvareRagSearchDiagnosticsDto diagnostics,
        HooshvareRagRetrievalRequest request,
        string workspaceName,
        Exception exception,
        CancellationToken cancellationToken)
    {
        diagnostics.Outcome = HooshvareRagSearchOutcome.Unavailable;
        var embeddingsReason = TryReadEmbeddingsReason(exception);
        diagnostics.ReasonCode = embeddingsReason ?? diagnostics.ReasonCode;
        result.Chunks = [];
        result.UnavailableNotice = BuildUnavailableNotice(request);
        if (embeddingsReason == null)
        {
            await _circuit.OpenAsync(workspaceName, exception.GetType().Name, cancellationToken);
        }

        _logger.LogWarning(
            exception,
            "Hooshvare RAG search failed; continuing without retrieved context. HooshvareId={HooshvareId}, RagWorkspaceName={RagWorkspaceName}, ReasonCode={ReasonCode}",
            request.HooshvareId,
            workspaceName,
            diagnostics.ReasonCode);
        await _progressReporter.ReportAsync(new HooshvareTurnProgressDto
        {
            Stage = HooshvareTurnProgressStages.SearchingKb,
            Status = HooshvareTurnProgressStatuses.Failed
        }, cancellationToken);
    }

    private static string BuildUnavailableNotice(HooshvareRagRetrievalRequest request)
    {
        return HooshvareRagRuntimeOptionsDefaults.RagUnavailableNotice +
            (request.ResolvedProjectId.HasValue
                ? " Explain in the user's language that a HelpDesk administrator should check Project settings > AI assignments > RAG Indexing, assign a hooshvare using a workspace whose Embeddings connection test succeeds, and reindex the project articles. Testing or changing the chat workspace does not change the project's RAG Indexing assignment. Do not claim a specific replacement workspace is working without verification."
                : string.Empty);
    }

    private static void ApplyMemory(HooshvareRagRetrievalResult result, string? prior, string? next)
    {

        var capped = HooshvareRagRuntimeOptionsDefaults.CapSessionMemory(next) ?? prior;

        result.Memory = capped;

        result.MemoryChanged = !string.Equals(prior ?? string.Empty, capped ?? string.Empty, StringComparison.Ordinal);

    }



    private static bool HasPlannerQuery(string? plannerQuery, string? message)

    {

        return !string.IsNullOrWhiteSpace(plannerQuery)

            && !string.Equals(plannerQuery.Trim(), message?.Trim(), StringComparison.Ordinal);

    }



    private SufiAIRagSearchRequest BuildSearchRequest(

        HooshvareRagRetrievalRequest request,

        string? query)

    {

        var options = request.Options;

        var metadataFilters = new Dictionary<string, string>(

            options.RagMetadataFilters ?? new Dictionary<string, string>(),

            StringComparer.OrdinalIgnoreCase);

        foreach (var contributor in _metadataContributors)

        {

            contributor.Contribute(request, metadataFilters);

        }

        ApplyFailClosedKnowledgeBaseVisibility(request, metadataFilters);

        var effectiveQuery = string.IsNullOrWhiteSpace(query) ? request.Input.Message : query.Trim();



        if (HooshvareRagSourceNames.IsHooshvareKnowledgeBase(options.RagSourceName))

        {

            // The library is private to one hooshvare; never widen it through project or custom filters.
            metadataFilters.Remove("projectId");

            metadataFilters[HooshvareKnowledgeLibraryConsts.HooshvareIdMetadataKey] = request.HooshvareId.ToString("D");

            effectiveQuery = PersianTextNormalizer.Normalize(effectiveQuery);

        }

        else if (request.ResolvedProjectId.HasValue)

        {

            metadataFilters["projectId"] = request.ResolvedProjectId.Value.ToString("D");

        }

        else if (options.RagFilterByProjectId)

        {

            var context = HooshvareRequestContextMetadata.TryParseContext(request.Input.MetadataJson);

            if (context.TryGetValue("projectId", out var projectId) && !string.IsNullOrWhiteSpace(projectId))

            {

                metadataFilters["projectId"] = projectId.Trim();

            }

        }



        return new SufiAIRagSearchRequest

        {

            WorkspaceName = request.RagWorkspaceName,

            Query = effectiveQuery,

            MaxResults = HooshvareRagRuntimeOptionsDefaults.ResolveTopK(options.RagTopK),

            MinSimilarity = HooshvareRagRuntimeOptionsDefaults.ResolveSearchMinSimilarity(options.RagMinSimilarity),

            SourceName = string.IsNullOrWhiteSpace(options.RagSourceName) ? null : options.RagSourceName.Trim(),

            MetadataFilters = metadataFilters

        };

    }



    /// <summary>

    /// Fail-closed guard for the HelpDesk knowledge base (sufi-chain#549). Audience filters normally decide

    /// visibility, but a purpose whose filter is missing or mis-registered must not silently retrieve

    /// internal articles: a non-staff purpose that set no visibility filter is narrowed to public ones.

    /// A filter that did set visibility keeps its value, so this cannot widen a customer-facing purpose

    /// and cannot loosen a staff one.

    /// </summary>

    private static void ApplyFailClosedKnowledgeBaseVisibility(

        HooshvareRagRetrievalRequest request,

        IDictionary<string, string> metadataFilters)

    {

        if (!HooshvareRagAudience.TargetsHelpDeskKnowledgeBase(request.Options.RagSourceName, request.HooshvareKey))

        {

            return;

        }

        if (HooshvareRagAudience.IsStaffAudience(request.HooshvareKey))

        {

            return;

        }

        if (metadataFilters.ContainsKey(HooshvareRagMetadataFilters.Visibility))

        {

            return;

        }

        metadataFilters[HooshvareRagMetadataFilters.Visibility] = HooshvareRagMetadataFilters.PublicVisibility;

    }



    private async Task<List<SufiAIDocumentChunk>> ExpandHitArticlesAsync(

        SufiAIRagSearchRequest searchRequest,

        HooshvareRuntimeOptions options,

        List<SufiAIDocumentChunk> retrieved,

        CancellationToken cancellationToken)

    {

        if (retrieved.Count == 0)

        {

            return retrieved;

        }



        var documentKey = HooshvareRagSourceNames.IsHooshvareKnowledgeBase(searchRequest.SourceName)

            ? HooshvareKnowledgeLibraryConsts.FileIdMetadataKey

            : "articleId";

        var articleIds = retrieved

            .Select(chunk => GetChunkMetadataString(chunk, documentKey) ?? chunk.SourceId)

            .Where(id => !string.IsNullOrWhiteSpace(id))

            .Distinct(StringComparer.OrdinalIgnoreCase)

            .Take(2)

            .ToList();

        if (articleIds.Count == 0)

        {

            return retrieved;

        }



        var maxResults = HooshvareRagRuntimeOptionsDefaults.ResolveArticleExpandMaxResults(

            options.RagArticleExpandMaxResults,

            options.RagTopK);

        var merged = new Dictionary<string, SufiAIDocumentChunk>(StringComparer.Ordinal);

        foreach (var chunk in retrieved)

        {

            merged[ChunkKey(chunk)] = chunk;

        }



        try

        {

            foreach (var articleId in articleIds)

            {

                cancellationToken.ThrowIfCancellationRequested();

                var filters = new Dictionary<string, string>(searchRequest.MetadataFilters, StringComparer.OrdinalIgnoreCase);

                filters[documentKey] = articleId!;



                var expanded = await _ragService.SearchAsync(

                    new SufiAIRagSearchRequest

                    {

                        WorkspaceName = searchRequest.WorkspaceName,

                        Query = searchRequest.Query,

                        MaxResults = maxResults,

                        MinSimilarity = HooshvareRagRuntimeOptionsDefaults.ResolveArticleExpandMinSimilarity(

                            options.RagArticleExpandMinSimilarity),

                        SourceName = searchRequest.SourceName,

                        MetadataFilters = filters

                    },

                    cancellationToken);



                foreach (var chunk in expanded.Chunks ?? [])

                {

                    merged[ChunkKey(chunk)] = chunk;

                }

            }

        }

        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)

        {

            throw;

        }

        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)

        {

            _logger.LogWarning(

                exception,

                "Hooshvare RAG article expand failed; keeping the original hit passages.");

        }



        return merged.Values

            .OrderByDescending(chunk => chunk.Score)

            .Take(maxResults)

            .ToList();

    }



    private static string? TryReadEmbeddingsReason(Exception exception)

    {

        for (Exception? current = exception; current != null; current = current.InnerException)

        {

            if (current is EmbeddingModelRetiredException)

            {

                return AIErrorCodes.EmbeddingModelRetired;

            }



            if (current is not BusinessException business || string.IsNullOrWhiteSpace(business.Code))

            {

                continue;

            }



            if (business.Code == AIErrorCodes.EmbeddingsModelNotConfigured

                || business.Code == AIErrorCodes.EmbeddingsCredentialsMissing

                || business.Code == AIErrorCodes.EmbeddingModelRetired)

            {

                return business.Code;

            }

        }



        return null;

    }



    private static string ChunkKey(SufiAIDocumentChunk chunk) =>

        !string.IsNullOrWhiteSpace(chunk.Id)

            ? chunk.Id

            : chunk.Content ?? Guid.NewGuid().ToString("N");



    private static string? GetChunkMetadataString(SufiAIDocumentChunk chunk, params string[] keys)

    {

        foreach (var key in keys)

        {

            if (chunk.Metadata.TryGetValue(key, out var value) && value != null)

            {

                var text = value.ToString();

                if (!string.IsNullOrWhiteSpace(text))

                {

                    return text;

                }

            }

        }



        return null;

    }

}

