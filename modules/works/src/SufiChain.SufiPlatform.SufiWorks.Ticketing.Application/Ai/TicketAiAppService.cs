using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Hooshvare;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Hooshvare;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;

/// <summary>
/// Grounded AI assist for tickets. SuggestReply, Summarize, and Triage use <see cref="IHooshvareRuntimeAppService"/>
/// with the project's Ticketing workspace purpose, then the seeded key. All operations are draft-only; the agent posts explicitly via <see cref="ITicketCommentAppService"/>.
/// </summary>
[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketAiAppService : SufiApplicationService, ITicketAiAppService
{
    private static readonly Regex SearchPayload = new(
        @"\{\s*""search""\s*:\s*""((?:\\.|[^""\\])*)""\s*\}",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly ITicketRepository _ticketRepository;
    private readonly IHooshvareRuntimeAppService? _hooshvareRuntime;
    private readonly IPlatformHooshvareResolver? _hooshvareResolver;
    private readonly TicketAiHooshvareSelector _hooshvareSelector;
    private List<TicketAiCitationDto> _searchCitations = [];

    public TicketAiAppService(
        ITicketRepository ticketRepository,
        IHooshvareRuntimeAppService hooshvareRuntime,
        IPlatformHooshvareResolver hooshvareResolver,
        TicketAiHooshvareSelector hooshvareSelector)
    {
        _ticketRepository = ticketRepository;
        _hooshvareRuntime = hooshvareRuntime;
        _hooshvareResolver = hooshvareResolver;
        _hooshvareSelector = hooshvareSelector;
    }

    public TicketAiAppService(IServiceProvider serviceProvider)
    {
        _ticketRepository = serviceProvider.GetRequiredService<ITicketRepository>();
        _hooshvareRuntime = serviceProvider.GetService<IHooshvareRuntimeAppService>();
        _hooshvareResolver = serviceProvider.GetService<IPlatformHooshvareResolver>();
        _hooshvareSelector = serviceProvider.GetRequiredService<TicketAiHooshvareSelector>();
    }

    [Authorize(TicketingPermissions.UseAiSuggestions)]
    public virtual async Task<TicketAiAvailabilityDto> GetAvailabilityAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsFeatureEnabledAsync())
        {
            return UnavailableAll(TicketingErrorCodes.AiFeatureDisabled);
        }

        if (_hooshvareRuntime == null)
        {
            return UnavailableAll(TicketingErrorCodes.AiHooshvareNotFound);
        }

        var ticket = await LoadTicketAsync(ticketId);
        var suggest = await _hooshvareSelector.SelectAsync(
            ticket.ProjectId,
            HelpDeskAgentReplyHooshvareKeys.Key,
            cancellationToken);
        var triage = await _hooshvareSelector.SelectAsync(
            ticket.ProjectId,
            HelpDeskTicketTriageHooshvareKeys.Key,
            cancellationToken);
        var draft = await _hooshvareSelector.SelectAsync(
            ticket.ProjectId,
            HelpDeskKbDraftHooshvareKeys.Key,
            cancellationToken);

        return new TicketAiAvailabilityDto
        {
            SuggestReplyAvailable = suggest.IsReady,
            TriageAvailable = triage.IsReady,
            KbDraftAvailable = draft.IsReady,
            SuggestReplyUnavailableReasonCode = suggest.IsReady ? null : suggest.UnavailableReasonCode,
            TriageUnavailableReasonCode = triage.IsReady ? null : triage.UnavailableReasonCode,
            KbDraftUnavailableReasonCode = draft.IsReady ? null : draft.UnavailableReasonCode
        };
    }

    [Authorize(TicketingPermissions.UseAiSuggestions)]
    public virtual async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        if (!await IsFeatureEnabledAsync())
        {
            return false;
        }

        if (_hooshvareResolver == null)
        {
            return false;
        }

        var hooshvareId = await _hooshvareResolver.TryGetRuntimeIdByKeyAsync(
            HelpDeskAgentReplyHooshvareKeys.Key,
            cancellationToken);
        return hooshvareId != Guid.Empty;
    }

    [Authorize(TicketingPermissions.UseAiSuggestions)]
    public virtual async Task<TicketAiSuggestionDto> SuggestReplyAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        _searchCitations = [];
        if (!await IsFeatureEnabledAsync())
        {
            return new TicketAiSuggestionDto
            {
                Available = false,
                UnavailableReasonCode = TicketingErrorCodes.AiFeatureDisabled
            };
        }

        var ticket = await LoadTicketAsync(ticketId);
        var result = await SendAgentReplyAsync(
            ticket,
            ticketId,
            instruction: "Suggest reply",
            messagePrefix: "Suggest a concise, helpful public reply to the requester for this support ticket.",
            cancellationToken);

        if (result.Result == null)
        {
            return new TicketAiSuggestionDto
            {
                Available = false,
                UnavailableReasonCode = result.ReasonCode
            };
        }

        var cleaned = await CleanSuggestionAsync(result.Result, ticket);
        if (!cleaned.Available)
        {
            return new TicketAiSuggestionDto
            {
                Available = false,
                UnavailableReasonCode = cleaned.ReasonCode
            };
        }

        return new TicketAiSuggestionDto
        {
            Available = true,
            Suggestion = cleaned.Text,
            UsedRag = cleaned.UsedRag,
            Citations = _searchCitations.Count > 0
                ? _searchCitations
                : cleaned.UsedRag ? MapCitations(result.Result) : []
        };
    }

    [Authorize(TicketingPermissions.UseAiSuggestions)]
    public virtual async Task<TicketAiSummaryDto> SummarizeAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        if (!await IsFeatureEnabledAsync())
        {
            return new TicketAiSummaryDto
            {
                Available = false,
                UnavailableReasonCode = TicketingErrorCodes.AiFeatureDisabled
            };
        }

        var ticket = await LoadTicketAsync(ticketId);
        var result = await SendAgentReplyAsync(
            ticket,
            ticketId,
            instruction: "Summarize",
            messagePrefix: "Summarize this support ticket thread for an agent in a few sentences. This is an internal summary, not a customer reply.",
            cancellationToken);

        if (result.Result == null)
        {
            return new TicketAiSummaryDto
            {
                Available = false,
                UnavailableReasonCode = result.ReasonCode
            };
        }

        return new TicketAiSummaryDto
        {
            Available = true,
            Summary = result.Result.Message
        };
    }

    [Authorize(TicketingPermissions.UseAiSuggestions)]
    public virtual async Task<TicketAiTriageDto> TriageAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        if (!await IsFeatureEnabledAsync())
        {
            return new TicketAiTriageDto
            {
                Available = false,
                UnavailableReasonCode = TicketingErrorCodes.AiFeatureDisabled
            };
        }

        var ticket = await LoadTicketAsync(ticketId);
        var selection = await _hooshvareSelector.SelectAsync(
            ticket.ProjectId,
            HelpDeskTicketTriageHooshvareKeys.Key,
            cancellationToken);
        if (!selection.IsReady)
        {
            return new TicketAiTriageDto
            {
                Available = false,
                UnavailableReasonCode = selection.UnavailableReasonCode
            };
        }

        var thread = TicketHooshvareContextBuilder.BuildThreadText(ticket);
        var message = $"Triage this support ticket: suggest priority, work queue, and rationale.\n\n" +
                      $"Ticket subject: {ticket.Subject}\nDescription: {ticket.Description}\n\nThread:\n{thread}";

        var sent = await TrySendAsync(new HooshvareRuntimeRequestDto
        {
            HooshvareId = selection.HooshvareId,
            Message = message,
            SessionId = ticketId,
            MetadataJson = TicketHooshvareContextBuilder.BuildTriageMetadataJson(ticket, ticketId),
            PersistChatSession = false
        }, ticketId, cancellationToken);

        if (sent.Result == null)
        {
            return new TicketAiTriageDto
            {
                Available = false,
                UnavailableReasonCode = sent.ReasonCode
            };
        }

        return new TicketAiTriageDto
        {
            Available = true,
            Recommendation = sent.Result.Message
        };
    }

    [Authorize(TicketingPermissions.UseAiSuggestions)]
    public virtual async Task<TicketAiTextDto> SuggestAssigneeAndLabelsAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        if (!await IsFeatureEnabledAsync())
        {
            return new TicketAiTextDto { Available = false, UnavailableReasonCode = TicketingErrorCodes.AiFeatureDisabled };
        }

        var ticket = await LoadTicketAsync(ticketId);
        var selection = await _hooshvareSelector.SelectAsync(ticket.ProjectId, HelpDeskTicketTriageHooshvareKeys.Key, cancellationToken);
        if (!selection.IsReady)
        {
            return new TicketAiTextDto { Available = false, UnavailableReasonCode = selection.UnavailableReasonCode };
        }

        var thread = TicketHooshvareContextBuilder.BuildThreadText(ticket);
        var sent = await TrySendAsync(new HooshvareRuntimeRequestDto
        {
            HooshvareId = selection.HooshvareId,
            Message = "SuggestAssignee: name who should own this ticket and list short label names, one per line. " +
                      "This is a draft only. Do not claim the ticket was assigned or labeled.\n\n" +
                      $"Ticket subject: {ticket.Subject}\nDescription: {ticket.Description}\n\nThread:\n{thread}",
            SessionId = ticketId,
            MetadataJson = TicketHooshvareContextBuilder.BuildTriageMetadataJson(ticket, ticketId),
            PersistChatSession = false
        }, ticketId, cancellationToken);
        if (sent.Result == null)
        {
            return new TicketAiTextDto { Available = false, UnavailableReasonCode = sent.ReasonCode };
        }

        return new TicketAiTextDto { Available = true, Text = sent.Result.Message ?? string.Empty };
    }

    [Authorize(TicketingPermissions.UseAiSuggestions)]
    public virtual Task<TicketAiSuggestionDto> DraftReplyAsync(Guid ticketId, CancellationToken cancellationToken = default)
        => SuggestReplyAsync(ticketId, cancellationToken);

    [Authorize(TicketingPermissions.UseAiSuggestions)]
    public virtual async Task<TicketAiSubtaskSplitDto> SplitIntoSubtasksAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        if (!await IsFeatureEnabledAsync())
        {
            return new TicketAiSubtaskSplitDto { Available = false, UnavailableReasonCode = TicketingErrorCodes.AiFeatureDisabled };
        }

        var ticket = await LoadTicketAsync(ticketId);
        var result = await SendAgentReplyAsync(
            ticket,
            ticketId,
            instruction: "SplitSubtasks",
            messagePrefix: "SplitSubtasks: return one subtask title per line and nothing else. Do not create tickets. This is a draft only.",
            cancellationToken);
        if (result.Result == null)
        {
            return new TicketAiSubtaskSplitDto { Available = false, UnavailableReasonCode = result.ReasonCode };
        }

        var draft = result.Result.Message ?? string.Empty;
        return new TicketAiSubtaskSplitDto
        {
            Available = true,
            Draft = draft,
            Titles = TicketAiSubtaskTitles.Parse(draft)
        };
    }

    protected virtual async Task<Ticket> LoadTicketAsync(Guid ticketId)
    {
        var ticket = await _ticketRepository.FindAsync(ticketId, includeDetails: true)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", ticketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);
        return ticket;
    }

    protected virtual async Task<bool> IsFeatureEnabledAsync()
    {
        if (await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.TicketingAiSuggestions))
        {
            return true;
        }

        Logger.LogWarning(
            "Ticket AI suggestions feature is disabled. Feature={Feature}",
            HelpDeskFeatures.Names.TicketingAiSuggestions);
        return false;
    }

    protected virtual async Task<(HooshvareRuntimeResultDto? Result, string? ReasonCode)> SendAgentReplyAsync(
        Ticket ticket,
        Guid ticketId,
        string instruction,
        string messagePrefix,
        CancellationToken cancellationToken)
    {
        var selection = await _hooshvareSelector.SelectAsync(
            ticket.ProjectId,
            HelpDeskAgentReplyHooshvareKeys.Key,
            cancellationToken);
        if (!selection.IsReady)
        {
            return (null, selection.UnavailableReasonCode);
        }

        var thread = TicketHooshvareContextBuilder.BuildThreadText(ticket);
        var message = $"{messagePrefix}\n\n" +
                      "Write the reply as plain sentences. Do not call tools, do not emit JSON, and do not wrap the reply in a tool payload.\n\n" +
                      $"Ticket subject: {ticket.Subject}\nDescription: {ticket.Description}\n\nThread:\n{thread}";

        return await TrySendAsync(new HooshvareRuntimeRequestDto
        {
            HooshvareId = selection.HooshvareId,
            Message = message,
            ConversationHistory = BuildHistory(ticket),
            SessionId = ticketId,
            MetadataJson = TicketHooshvareContextBuilder.BuildAgentReplyMetadataJson(ticket, ticketId, instruction),
            PersistChatSession = false
        }, ticketId, cancellationToken);
    }

    protected virtual async Task<(HooshvareRuntimeResultDto? Result, string? ReasonCode)> TrySendAsync(
        HooshvareRuntimeRequestDto request,
        Guid ticketId,
        CancellationToken cancellationToken)
    {
        // 9.4 (sufi-chain#340): the 60s SendTimeout is removed. The request token (user abort, circuit
        // close, shutdown) is the only cancellation source; a slow provider simply takes longer.
        if (_hooshvareRuntime == null)
        {
            return (null, TicketingErrorCodes.AiHooshvareNotFound);
        }

        try
        {
            var result = await _hooshvareRuntime.SendAsync(request, cancellationToken);
            return (result, null);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.LogError(
                ex,
                "Ticket AI send failed. TicketId={TicketId} HooshvareId={HooshvareId}",
                ticketId,
                request.HooshvareId);
            return (null, TicketingErrorCodes.AiFailed);
        }
    }

    protected virtual async Task<(bool Available, string Text, bool UsedRag, string? ReasonCode)> CleanSuggestionAsync(
        HooshvareRuntimeResultDto result,
        Ticket ticket)
    {
        var message = result.Message ?? string.Empty;
        if (TryReadSearchQuery(message, out var query, out var remainder) && string.IsNullOrWhiteSpace(remainder))
        {
            return await ReplyFromSearchAsync(query, ticket);
        }

        var stripped = SearchPayload.Replace(message, string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(stripped))
        {
            return (false, string.Empty, false, TicketingErrorCodes.AiFailed);
        }

        return (true, stripped, result.UsedRag, null);
    }

    protected virtual async Task<(bool Available, string Text, bool UsedRag, string? ReasonCode)> ReplyFromSearchAsync(
        string query,
        Ticket ticket)
    {
        var search = LazyServiceProvider?.LazyGetService<IKBSearchAppService>();
        if (search == null)
        {
            return (false, string.Empty, false, TicketingErrorCodes.AiFailed);
        }

        try
        {
            var hits = await search.SearchAsync(new KBSearchInput
            {
                Query = query,
                ProjectId = ticket.ProjectId,
                PublicOnly = false,
                MaxResultCount = 5
            });
            var snippet = string.Join(
                " ",
                hits.Items.Select(item => string.IsNullOrWhiteSpace(item.Snippet) ? item.Title : item.Title + ". " + item.Snippet)
                    .Where(text => !string.IsNullOrWhiteSpace(text)));
            if (string.IsNullOrWhiteSpace(snippet))
            {
                return (false, string.Empty, false, TicketingErrorCodes.SuggestReplyNoMatch);
            }

            _searchCitations = hits.Items
                .Select(item => new TicketAiCitationDto
                {
                    DocumentId = item.ArticleId.ToString("D"),
                    Title = item.Title,
                    SourceName = "HelpDesk.KB",
                    Snippet = item.Snippet ?? string.Empty
                })
                .ToList();
            return (true, snippet.Trim(), true, null);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Ticket suggest-reply search failed. TicketId={TicketId}", ticket.Id);
            return (false, string.Empty, false, TicketingErrorCodes.AiFailed);
        }
    }

    private static bool TryReadSearchQuery(string message, out string query, out string remainder)
    {
        query = string.Empty;
        remainder = message;
        var trimmed = message.Trim();
        if (trimmed.StartsWith('{') && trimmed.EndsWith('}'))
        {
            try
            {
                using var document = JsonDocument.Parse(trimmed);
                if (document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.TryGetProperty("search", out var search)
                    && search.ValueKind == JsonValueKind.String)
                {
                    query = search.GetString() ?? string.Empty;
                    remainder = string.Empty;
                    return !string.IsNullOrWhiteSpace(query);
                }
            }
            catch (JsonException)
            {
            }
        }

        var match = SearchPayload.Match(trimmed);
        if (!match.Success)
        {
            return false;
        }

        query = match.Groups[1].Value;
        remainder = SearchPayload.Replace(trimmed, string.Empty);
        return !string.IsNullOrWhiteSpace(query);
    }

    protected virtual List<TicketAiCitationDto> MapCitations(HooshvareRuntimeResultDto result)
    {
        return result.Citations
            .Select(citation => new TicketAiCitationDto
            {
                DocumentId = citation.DocumentId,
                Title = citation.Title,
                SourceName = citation.SourceName,
                Snippet = citation.Snippet,
                Score = citation.Score
            })
            .ToList();
    }

    protected virtual List<HooshvareChatMessageDto> BuildHistory(Ticket ticket)
    {
        return ticket.Comments
            .OrderBy(c => c.CreationTime)
            .TakeLast(TicketHooshvareContextBuilder.MaxHistoryComments)
            .Select(c => new HooshvareChatMessageDto
            {
                Role = c.SenderKind switch
                {
                    HelpDeskMessageSenderKind.Visitor => "user",
                    HelpDeskMessageSenderKind.Operator => "assistant",
                    HelpDeskMessageSenderKind.Ai => "assistant",
                    _ => "system"
                },
                Content = c.Body ?? string.Empty
            })
            .ToList();
    }

    private static TicketAiAvailabilityDto UnavailableAll(string reasonCode) =>
        new()
        {
            SuggestReplyUnavailableReasonCode = reasonCode,
            TriageUnavailableReasonCode = reasonCode,
            KbDraftUnavailableReasonCode = reasonCode
        };
}
