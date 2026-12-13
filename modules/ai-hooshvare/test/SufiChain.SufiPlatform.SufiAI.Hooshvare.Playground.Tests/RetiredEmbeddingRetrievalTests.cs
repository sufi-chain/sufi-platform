using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Playground.Tests;

public class RetiredEmbeddingRetrievalTests
{
    [Fact]
    public async Task RetrieveAsync_EmbeddingRetired410_ReturnsUnavailableAndLogsWarning()
    {
        var rag = new ThrowingRag(new BusinessException(AIErrorCodes.EmbeddingModelRetired));
        var result = await RetrieveAsync(new FixedPlanner(true), rag);

        Assert.Empty(result.Chunks);
        Assert.Equal(HooshvareRagSearchOutcome.Unavailable, result.Diagnostics.Outcome);
        Assert.Equal(AIErrorCodes.EmbeddingModelRetired, result.Diagnostics.ReasonCode);
        Assert.False(string.IsNullOrWhiteSpace(result.UnavailableNotice));
    }

    [Fact]
    public async Task RetrieveAsync_PlannerThrows_SkipsKnowledgeSearch()
    {
        var rag = new ThrowingRag(new InvalidOperationException("planner should not search"));
        var result = await RetrieveAsync(
            new ThrowingPlanner(new EmbeddingModelRetiredException("gone-model", EmbeddingProviderFailures.CapabilityChat)),
            rag);

        Assert.Empty(result.Chunks);
        Assert.Equal(HooshvareRagSearchOutcome.Unavailable, result.Diagnostics.Outcome);
        Assert.Equal(AIErrorCodes.EmbeddingModelRetired, result.Diagnostics.ReasonCode);
        Assert.Equal(0, rag.Searches);
    }

    private static Task<HooshvareRagRetrievalResult> RetrieveAsync(
        IHooshvareRagSearchPlanner planner,
        ThrowingRag rag)
    {
        var service = new HooshvareRagRetrievalService(
            rag,
            planner,
            new ClosedCircuit(),
            new SilentProgress(),
            NullLogger<HooshvareRagRetrievalService>.Instance);
        return service.RetrieveAsync(new HooshvareRagRetrievalRequest
        {
            HooshvareId = Guid.NewGuid(),
            Input = new HooshvareRuntimeRequestDto
            {
                HooshvareId = Guid.NewGuid(),
                Message = "where is the office"
            },
            Options = new HooshvareRuntimeOptions(),
            ChatWorkspaceName = "chat",
            RagWorkspaceName = "rag"
        });
    }

    private sealed class FixedPlanner : IHooshvareRagSearchPlanner
    {
        private readonly bool _searchKb;

        public FixedPlanner(bool searchKb) => _searchKb = searchKb;

        public Task<HooshvareRagPlannerDecision> DecideAsync(
            HooshvareRagPlannerRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new HooshvareRagPlannerDecision { SearchKb = _searchKb, Succeeded = true });
    }

    private sealed class ThrowingPlanner : IHooshvareRagSearchPlanner
    {
        private readonly Exception _exception;

        public ThrowingPlanner(Exception exception) => _exception = exception;

        public Task<HooshvareRagPlannerDecision> DecideAsync(
            HooshvareRagPlannerRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromException<HooshvareRagPlannerDecision>(_exception);
    }

    private sealed class ThrowingRag : ISufiAIRagService
    {
        private readonly Exception _exception;

        public ThrowingRag(Exception exception) => _exception = exception;

        public int Searches { get; private set; }

        public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task<SufiAIRagSearchResult> SearchAsync(SufiAIRagSearchRequest request, CancellationToken cancellationToken = default)
        {
            Searches++;
            return Task.FromException<SufiAIRagSearchResult>(_exception);
        }

        public Task IndexAsync(SufiAIRagIndexRequest request, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<SufiAIRagIndexDocumentResult> IndexDocumentAsync(
            SufiAIRagIndexDocumentRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new SufiAIRagIndexDocumentResult());

        public Task<int> CountAsync(SufiAIRagCountRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);

        public Task<SufiAIIndexingStatus> GetIndexingStatusAsync(
            string workspaceName,
            string sourceName,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new SufiAIIndexingStatus());
    }

    private sealed class ClosedCircuit : IHooshvareRagCircuitStore
    {
        public Task<bool> IsOpenAsync(string workspaceName, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task OpenAsync(string workspaceName, string? reason, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task CloseAsync(string workspaceName, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class SilentProgress : IHooshvareTurnProgressReporter
    {
        public Task ReportAsync(HooshvareTurnProgressDto progress, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
