using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Hooshvare;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.ETOs;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;

/// <summary>
/// AI-drafts KB article text from a resolved/closed ticket via the project's Ticketing purpose, then the KbDraft key, and consumes
/// <see cref="KBArticleSuggestedForTicketEto"/> to prepare draft-ready events.
/// Does not call KnowledgeBase app services synchronously.
/// </summary>
public class TicketKbDraftAppService :
    SufiApplicationService,
    ITicketKbDraftAppService,
    IDistributedEventHandler<KBArticleSuggestedForTicketEto>
{
    private readonly ITicketRepository _ticketRepository;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly IHooshvareRuntimeAppService? _hooshvareRuntime;
    private readonly TicketAiHooshvareSelector _hooshvareSelector;

    public TicketKbDraftAppService(
        ITicketRepository ticketRepository,
        IDistributedEventBus distributedEventBus,
        IHooshvareRuntimeAppService hooshvareRuntime,
        TicketAiHooshvareSelector hooshvareSelector)
    {
        _ticketRepository = ticketRepository;
        _distributedEventBus = distributedEventBus;
        _hooshvareRuntime = hooshvareRuntime;
        _hooshvareSelector = hooshvareSelector;
    }

    public TicketKbDraftAppService(IServiceProvider serviceProvider)
    {
        _ticketRepository = serviceProvider.GetRequiredService<ITicketRepository>();
        _distributedEventBus = serviceProvider.GetRequiredService<IDistributedEventBus>();
        _hooshvareRuntime = serviceProvider.GetService<IHooshvareRuntimeAppService>();
        _hooshvareSelector = serviceProvider.GetRequiredService<TicketAiHooshvareSelector>();
    }

    [Authorize(TicketingPermissions.UseAiSuggestions)]
    public virtual async Task<KbDraftFromTicketDto> CreateKbDraftFromTicketAsync(
        CreateKbDraftFromTicketInput input,
        CancellationToken cancellationToken = default)
    {
        if (!await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.TicketingAiSuggestions))
        {
            Logger.LogWarning(
                "Ticket AI suggestions feature is disabled. Feature={Feature}",
                HelpDeskFeatures.Names.TicketingAiSuggestions);
            throw new BusinessException(TicketingErrorCodes.AiFeatureDisabled);
        }

        var ticket = await _ticketRepository.FindAsync(input.TicketId, includeDetails: true)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", input.TicketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId, cancellationToken: cancellationToken);

        if (ticket.ResolvedAt == null && ticket.ClosedAt == null)
        {
            throw new BusinessException(TicketingErrorCodes.TicketNotResolved)
                .WithData("WorkflowStatusId", ticket.WorkflowStatusId);
        }

        if (input.ProjectId == Guid.Empty)
        {
            input.ProjectId = ticket.ProjectId ?? Guid.Empty;
        }
        else
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, cancellationToken: cancellationToken);
        }

        if (_hooshvareRuntime == null)
        {
            throw new BusinessException(TicketingErrorCodes.AiHooshvareNotFound);
        }

        var selection = await _hooshvareSelector.SelectAsync(
            input.ProjectId != Guid.Empty ? input.ProjectId : ticket.ProjectId,
            HelpDeskKbDraftHooshvareKeys.Key,
            cancellationToken);
        if (!selection.IsReady)
        {
            throw new BusinessException(selection.UnavailableReasonCode ?? TicketingErrorCodes.AiHooshvareNotFound);
        }

        var draftText = await DraftViaHooshvareAsync(ticket, input, selection.HooshvareId, cancellationToken);
        if (string.IsNullOrWhiteSpace(draftText))
        {
            throw new BusinessException(TicketingErrorCodes.KbDraftEmpty);
        }

        var title = !string.IsNullOrWhiteSpace(input.Title) ? input.Title! : ticket.Subject;

        ticket.AddEvent(TicketEventType.KbDraftCreated, Clock.Now, CurrentUser.Id, new ExtraPropertyDictionary
        {
            [TicketEventExtraPropertyKeys.KnowledgeBaseArticleId] = string.Empty,
            [TicketEventExtraPropertyKeys.DraftText] = draftText
        });
        await _ticketRepository.UpdateAsync(ticket);

        await _distributedEventBus.PublishAsync(new TicketKbDraftReadyEto
        {
            Id = GuidGenerator.Create(),
            TenantId = ticket.TenantId,
            OccurredAt = Clock.Now,
            TicketId = ticket.Id,
            ArticleId = null,
            DraftText = draftText
        });

        return new KbDraftFromTicketDto
        {
            ArticleId = null,
            Title = title,
            Content = draftText,
            Citations = []
        };
    }

    /// <summary>
    /// Prepares a ticket-side draft from a KB article suggestion (event-driven; no sync KB app service).
    /// </summary>
    [RemoteService(IsEnabled = false)]
    public virtual async Task HandleEventAsync(KBArticleSuggestedForTicketEto eventData)
    {
        var draftText = !string.IsNullOrWhiteSpace(eventData.Snippet)
            ? eventData.Snippet!
            : eventData.Title;

        if (string.IsNullOrWhiteSpace(draftText))
        {
            return;
        }

        await _distributedEventBus.PublishAsync(new TicketKbDraftReadyEto
        {
            Id = GuidGenerator.Create(),
            TenantId = eventData.TenantId,
            OccurredAt = Clock.Now,
            TicketId = eventData.TicketId,
            ArticleId = eventData.ArticleId,
            DraftText = draftText
        });
    }

    protected virtual async Task<string> DraftViaHooshvareAsync(
        Ticket ticket,
        CreateKbDraftFromTicketInput input,
        Guid hooshvareId,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        var thread = TicketHooshvareContextBuilder.BuildThreadText(ticket);
        var message = "Draft a concise knowledge-base article in markdown from this resolved support ticket. " +
                      "Include a short summary, the problem, and the resolution steps.\n\n" +
                      $"Ticket subject: {ticket.Subject}\nDescription: {ticket.Description}\n\nThread:\n{thread}";

        var projectId = input.ProjectId != Guid.Empty
            ? input.ProjectId
            : ticket.ProjectId ?? Guid.Empty;

        // A confirmed draft outlives the Blazor circuit. The request token is not passed to the send.
        var request = new HooshvareRuntimeRequestDto
        {
            HooshvareId = hooshvareId,
            Message = message,
            SessionId = ticket.Id,
            MetadataJson = TicketHooshvareContextBuilder.BuildKbDraftMetadataJson(ticket, projectId),
            PersistChatSession = false
        };

        try
        {
            return await SendDraftOnceAsync(_hooshvareRuntime, request);
        }
        catch (ObjectDisposedException ex)
        {
            Logger.LogWarning(
                ex,
                "KB draft AI send hit a disposed scope. TicketId={TicketId} HooshvareId={HooshvareId}. Retrying once.",
                ticket.Id,
                hooshvareId);
            return await SendDraftRetryAsync(request);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (BusinessException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.LogError(
                ex,
                "KB draft AI send failed. TicketId={TicketId} HooshvareId={HooshvareId}",
                ticket.Id,
                hooshvareId);
            throw new BusinessException(TicketingErrorCodes.AiFailed);
        }
    }

    private async Task<string> SendDraftRetryAsync(HooshvareRuntimeRequestDto request)
    {
        var factory = LazyServiceProvider?.LazyGetService<IServiceScopeFactory>();
        if (factory != null)
        {
            using var scope = factory.CreateScope();
            var runtime = scope.ServiceProvider.GetService<IHooshvareRuntimeAppService>();
            if (runtime != null)
            {
                return await SendDraftOnceAsync(runtime, request);
            }
        }

        if (_hooshvareRuntime == null)
        {
            throw new BusinessException(TicketingErrorCodes.AiHooshvareNotFound);
        }

        return await SendDraftOnceAsync(_hooshvareRuntime, request);
    }

    private static async Task<string> SendDraftOnceAsync(
        IHooshvareRuntimeAppService runtime,
        HooshvareRuntimeRequestDto request)
    {
        var result = await runtime.SendAsync(request, CancellationToken.None);
        return result.Message;
    }
}
