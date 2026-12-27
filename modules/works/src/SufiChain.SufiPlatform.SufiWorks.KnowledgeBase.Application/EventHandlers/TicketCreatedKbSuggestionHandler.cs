using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ETOs;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EventHandlers;

/// <summary>
/// Stub saga step: on ticket creation, suggest the first published KB article for the ticket's project.
/// </summary>
public class TicketCreatedKbSuggestionHandler :
    IDistributedEventHandler<TicketCreatedEto>,
    ITransientDependency
{
    private readonly IKBArticleRepository _articleRepository;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;
    private readonly ILogger<TicketCreatedKbSuggestionHandler> _logger;
    private readonly IDistributedEventIdempotencyStore _idempotencyStore;

    public TicketCreatedKbSuggestionHandler(
        IKBArticleRepository articleRepository,
        IDistributedEventBus distributedEventBus,
        IGuidGenerator guidGenerator,
        IClock clock,
        ILogger<TicketCreatedKbSuggestionHandler> logger,
        IDistributedEventIdempotencyStore idempotencyStore)
    {
        _articleRepository = articleRepository;
        _distributedEventBus = distributedEventBus;
        _guidGenerator = guidGenerator;
        _clock = clock;
        _logger = logger;
        _idempotencyStore = idempotencyStore;
    }

    [UnitOfWork]
    public virtual async Task HandleEventAsync(TicketCreatedEto eventData)
    {
        if (eventData.Id != Guid.Empty &&
            !await _idempotencyStore.TryBeginAsync(eventData.Id, eventData.TenantId))
        {
            _logger.LogDebug(
                "Skipping duplicate KB suggestion for ticket {TicketId}, EventId={EventId}",
                eventData.TicketId,
                eventData.Id);
            return;
        }

        if (eventData.ProjectId is not Guid projectId || projectId == Guid.Empty)
        {
            _logger.LogDebug(
                "Skipping KB suggestion for ticket {TicketId}: no project id.",
                eventData.TicketId);
            return;
        }

        var published = await _articleRepository.GetPublishedListAsync(
            projectId,
            languageCode: null,
            categoryId: null,
            includeDetails: true);

        var article = published.FirstOrDefault();
        if (article == null)
        {
            _logger.LogDebug(
                "No published KB article for project {ProjectId}; skipping suggestion for ticket {TicketId}.",
                projectId,
                eventData.TicketId);
            return;
        }

        var translation = article.Translations.FirstOrDefault();
        var title = translation?.Title ?? article.Id.ToString("D");
        var snippet = translation?.Content;
        if (!string.IsNullOrEmpty(snippet) && snippet.Length > 280)
        {
            snippet = snippet[..280];
        }

        await _distributedEventBus.PublishAsync(new KBArticleSuggestedForTicketEto
        {
            Id = _guidGenerator.Create(),
            TenantId = eventData.TenantId,
            OccurredAt = _clock.Now,
            TicketId = eventData.TicketId,
            ArticleId = article.Id,
            Title = title,
            Snippet = snippet
        });
    }
}
