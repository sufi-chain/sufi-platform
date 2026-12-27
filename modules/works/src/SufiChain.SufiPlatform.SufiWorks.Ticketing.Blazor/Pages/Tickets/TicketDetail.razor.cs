using Microsoft.AspNetCore.Components;
using Volo.Abp.Domain.Entities;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Timing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Realtime;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.Tags.Tags;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Links;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.UI.Blazor.Layout;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Feedback;
using Microsoft.AspNetCore.Authorization;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Tickets;

public partial class TicketDetail : TicketingComponentBase
{
    private EntityBreadcrumbTracker? _ticketCrumb;
    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Transition = "transition";
        public const string Suggest = "suggest";
        public const string Summarize = "summarize";
        public const string Triage = "triage";
        public const string DraftReply = "draft-reply";
        public const string SuggestAssignee = "suggest-assignee";
        public const string Split = "split";
        public const string KbDraft = "kb-draft";
        public const string Claim = "claim";
        public const string Reassign = "reassign";
        public const string Refer = "refer";
        public const string DeleteAttachment = "delete-attachment";
    }

    [Parameter] public Guid TicketId { get; set; }

    /// <summary>Shown inside the board side panel. Keeps the parent page title.</summary>
    [Parameter] public bool Panel { get; set; }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketAppService TicketAppService => LazyGetRequiredService(ref _ticketAppService);
    private ITicketAppService? _ticketAppService;

    private ITicketCommentAppService CommentAppService => LazyGetRequiredService(ref _commentAppService);
    private ITicketCommentAppService? _commentAppService;

    private ITicketTimelineAppService TimelineAppService => LazyGetRequiredService(ref _timelineAppService);
    private ITicketTimelineAppService? _timelineAppService;

    private ITicketAiAppService AiAppService => LazyGetRequiredService(ref _aiAppService);
    private ITicketAiAppService? _aiAppService;

    private ITicketKbDraftAppService KbDraftAppService => LazyGetRequiredService(ref _kbDraftAppService);
    private ITicketKbDraftAppService? _kbDraftAppService;

    private ITicketFileAppService FileAppService => LazyGetRequiredService(ref _fileAppService);
    private ITicketFileAppService? _fileAppService;

    private ITicketStatusHistoryAppService? StatusHistoryAppService => LazyGetService(ref _statusHistoryAppService);
    private ITicketStatusHistoryAppService? _statusHistoryAppService;

    private ITicketingHubClientService? TicketingHub => LazyGetService(ref _ticketingHub);
    private ITicketingHubClientService? _ticketingHub;

    private TicketDto? _ticket;
    private string _issueTypeId = string.Empty;
    private string _parentId = string.Empty;
    private List<TicketCustomFieldValueDto> _issueFields = [];
    private List<TicketTransitionOptionDto> _transitions = [];
    private ITicketWatcherAppService WatcherAppService => LazyGetRequiredService(ref _watchers);
    private ITicketWatcherAppService? _watchers;
    private List<TicketWatcherDto> _watcherRows = [];
    private bool _screenOpen;
    private bool _screenRequireComment;
    private string _screenComment = string.Empty;
    private TicketTransitionOptionDto? _screenMove;
    private List<ScreenFieldRow> _screenFields = [];
    private bool _loaded;
    private bool _notFound;
    private bool _loadFailed;
    private List<TicketCommentDto> _comments = new();
    private List<ChatTimelineMessage> _conversationMessages = new();
    private List<TicketEventDto> _events = new();
    private bool _canUseAi;
    private bool _suggestAvailable;
    private bool _triageAvailable;
    private bool _kbDraftAvailable;
    private string? _suggestReason;
    private string? _triageReason;
    private string? _kbDraftReason;
    private bool _canCreateComments;
    private string _aiSuggestion = string.Empty;
    private bool _aiUsedRag;
    private bool _aiShowGrounding;
    private List<TicketAiCitationDto> _aiCitations = new();
    private string? _newComment;
    private List<TicketAgentOptionDto> _assignmentCandidates = [];
    private bool _canChangeAssignee;
    private bool _reassignOpen;
    private List<TagDto> _ticketTags = [];
    private bool _showMore;
    private bool _moreMenuOpen;
    private bool _statusMenuOpen;
    private string _selectedAgentId = string.Empty;
    private Guid? _reassignUserId;
    private IReadOnlyList<Guid> WatcherIds => _watcherRows.Select(row => row.UserId).ToList();
    private bool _referOpen;
    private Guid? _referOrganizationUnitId;
    private string _referReason = string.Empty;
    private List<TicketStatusHistoryItemDto> _statusHistory = [];
    private long _statusHistoryTotal;
    private const int StatusHistoryPageSize = 10;
    private ITicketingHubClientService? _hub;
    private Func<TicketingRealtimeEventDto, Task>? _hubHandler;
    private Guid _hubTicketId;
    private bool _hubWatching;
    private Guid _loadedTicketId;

    private bool CanConfirmReassign => _reassignUserId is Guid agentId && agentId != Guid.Empty;

    private bool CanConfirmRefer => _referOrganizationUnitId is Guid organizationUnitId
        && organizationUnitId != Guid.Empty
        && organizationUnitId != _ticket?.OrganizationUnitId;

    protected override async Task OnInitializedAsync()
    {
        _loadedTicketId = TicketId;
        _canCreateComments = await AuthorizationService.IsGrantedAsync(TicketingPermissions.Comments.Create);
        _canUseAi = await AuthorizationService.IsGrantedAsync(TicketingPermissions.UseAiSuggestions);
        await LoadAsync();
    }

    protected override async Task OnParametersSetAsync()
    {
        if (TicketId == _loadedTicketId)
        {
            return;
        }

        _loadedTicketId = TicketId;
        _loaded = false;
        await LoadAsync();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ticketCrumb?.Dispose();
            var watching = _hubWatching;
            var hub = _hub;
            var ticketId = _hubTicketId;
            _hubWatching = false;
            if (hub != null && _hubHandler != null)
            {
                hub.TicketChanged -= _hubHandler;
            }

            if (watching && hub != null)
            {
                _ = hub.UnwatchTicketAsync(ticketId);
            }
        }

        base.Dispose(disposing);
    }

    private async Task LoadAsync()
    {
        _notFound = false;
        _loadFailed = false;
        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                _ticket = await TicketAppService.GetAsync(TicketId);
                _transitions = await TicketAppService.GetAvailableTransitionsAsync(TicketId) ?? [];
                _watcherRows = await WatcherAppService.GetListAsync(TicketId);
            }
            catch (EntityNotFoundException)
            {
                _ticket = null;
                _notFound = true;
                return;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _ticket = null;
                _loadFailed = true;
                Logger.LogWarning(exception, "Ticket {TicketId} failed to load.", TicketId);
                return;
            }

            CopyIssue(_ticket);
            await LoadTicketTagsAsync();
            await ReloadConversationAsync();
            await LoadStatusHistoryAsync(append: false);
            await WatchHubAsync();
            ApplyStoredKbDraft();
            await LoadAssignmentCandidatesAsync();
            if (!Panel && !HelpDeskEmbedded)
            {
                var number = _ticket?.Number;
                var subject = _ticket?.Subject;
                PageLayout.Title = string.IsNullOrWhiteSpace(number)
                    ? L["Menu:TicketingTickets"]
                    : string.IsNullOrWhiteSpace(subject) ? number : $"{number} — {subject}";
                (_ticketCrumb ??= new EntityBreadcrumbTracker(PageLayout, action => InvokeAsync(action))).Set(number);
            }

            await LoadAiAvailabilityAsync();
        }, LoadingKeys.Load);
        _loaded = true;
    }

    private void CopyIssue(TicketDto? ticket)
    {
        if (ticket == null)
        {
            _issueTypeId = string.Empty;
            _parentId = string.Empty;
            _issueFields = [];
            return;
        }

        _issueTypeId = ticket.IssueTypeId?.ToString("D") ?? string.Empty;
        _parentId = ticket.ParentTicketId?.ToString("D") ?? string.Empty;
        _issueFields = ticket.CustomFields
            .Select(field => new TicketCustomFieldValueDto
            {
                FieldKey = field.FieldKey,
                Label = field.Label,
                Value = field.Value,
                Kind = field.Kind
            })
            .ToList();
    }

    private async Task SaveIssueAsync()
    {
        if (_ticket == null)
        {
            return;
        }

        var updated = await TicketAppService.UpdateAsync(_ticket.Id, new UpdateTicketInput
        {
            Subject = _ticket.Subject,
            Description = _ticket.Description,
            ProjectId = _ticket.ProjectId,
            CategoryId = _ticket.CategoryId,
            SetIssueType = true,
            IssueTypeId = Guid.TryParse(_issueTypeId, out var issueTypeId) ? issueTypeId : null,
            SetParent = true,
            ParentTicketId = Guid.TryParse(_parentId, out var parentId) ? parentId : null,
            SetCustomFields = true,
            CustomFields = _issueFields
                .Select(field => new TicketCustomFieldInput { FieldKey = field.FieldKey, Value = field.Value })
                .ToList()
        });
        _ticket = updated;
        CopyIssue(updated);
        await Message.SuccessAsync(L["Ticketing:Saved"]);
    }

    /// <summary>
    /// Refresh thread without the page-level Load spinner (avoids composer flicker after send).
    /// </summary>
    private async Task ReloadConversationAsync()
    {
        _comments = await CommentAppService.GetListAsync(TicketId);
        _conversationMessages = MapCommentsToConversation(_comments);
        _events = await TimelineAppService.GetListAsync(TicketId);
    }

    private List<ChatTimelineMessage> MapCommentsToConversation(IEnumerable<TicketCommentDto> comments)
    {
        return comments
            .OrderBy(c => c.CreationTime)
            .Select(comment => TicketCommentTimelineMapper.ToTimelineMessage(
                comment,
                comment.IsInternalNote
                    ? L["Ticketing:InternalNote"].Value
                    : L[$"Ticketing:Sender:{comment.SenderKind}"].Value))
            .ToList();
    }

    private Task OnComposerDraftChanged(string? value)
    {
        _newComment = value;
        return Task.CompletedTask;
    }

    private async Task OnComposerSentAsync()
    {
        _newComment = string.Empty;
        await Message.SuccessAsync(L["Ticketing:Saved"]);
        await ReloadConversationAsync();
    }

    private async Task SuggestReplyIntoComposerAsync()
    {
        await SuggestReplyAsync();
        if (!string.IsNullOrWhiteSpace(_aiSuggestion))
        {
            _newComment = _aiSuggestion;
        }
    }

    private async Task RefreshAsync() => await LoadAsync();

    private async Task TransitionAsync(Func<Guid, Task<TicketDto>> action, string key)
    {
        TicketDto? updated = null;
        await ExecuteWithLoadingAsync(async () =>
        {
            updated = await action(TicketId);
            if (updated != null)
            {
                _ticket = updated;
            }

            await Message.SuccessAsync(L["Ticketing:Saved"]);
        }, key);
        await LoadAsync();
        if (updated != null && _ticket != null && _ticket.WorkflowStatusId != updated.WorkflowStatusId)
        {
            _ticket = updated;
            await InvokeStateHasChangedSafeAsync();
        }
    }

    private Task StartAsync() => TransitionAsync(id => TicketAppService.StartAsync(id), LoadingKeys.Transition);
    private Task ResolveAsync() => TransitionAsync(id => TicketAppService.ResolveAsync(id, new ResolveTicketInput()), LoadingKeys.Transition);
    private Task CloseAsync() => TransitionAsync(id => TicketAppService.CloseAsync(id), LoadingKeys.Transition);
    private Task ReopenAsync() => TransitionAsync(id => TicketAppService.ReopenAsync(id), LoadingKeys.Transition);
    private Task CancelAsync() => TransitionAsync(id => TicketAppService.CancelAsync(id), LoadingKeys.Transition);
    private Task ResumeAsync() => TransitionAsync(id => TicketAppService.ResumeAsync(id), LoadingKeys.Transition);

    private Task MoveAsync(TicketTransitionOptionDto move)
    {
        if (move.RequiresScreen)
        {
            return OpenScreenAsync(move);
        }

        if (move.Name == "Resolve")
        {
            return TransitionAsync(id => TicketAppService.ResolveAsync(id, new ResolveTicketInput()), LoadingKeys.Transition);
        }

        return TransitionAsync(id => TicketAppService.TransitionAsync(id, move.ToStatusId), LoadingKeys.Transition);
    }

    private async Task OpenScreenAsync(TicketTransitionOptionDto move)
    {
        var screen = await TicketAppService.GetTransitionScreenAsync(TicketId, move.ToStatusId);
        _screenMove = move;
        _screenRequireComment = screen.RequireComment;
        _screenComment = string.Empty;
        _screenFields = screen.Fields.Select(field => new ScreenFieldRow
        {
            Name = field.Name,
            Label = field.DisplayName,
            IsRequired = field.IsRequired
        }).ToList();
        _screenOpen = true;
    }

    private async Task ConfirmScreenAsync()
    {
        if (_screenMove == null)
        {
            return;
        }

        var fields = _screenFields.ToDictionary(field => field.Name, field => field.Value);
        var move = _screenMove;
        await ExecuteWithLoadingAsync(async () =>
        {
            await TicketAppService.SubmitTransitionAsync(TicketId, new SubmitTicketTransitionInput
            {
                ToStatusId = move.ToStatusId,
                Comment = _screenComment,
                Fields = fields
            });
            await Message.SuccessAsync(L["Ticketing:Saved"]);
        }, LoadingKeys.Transition);
        _screenOpen = false;
        await LoadAsync();
    }

    private Task OnReassignUserChanged(Guid? userId)
    {
        _reassignUserId = userId;
        _selectedAgentId = userId?.ToString() ?? string.Empty;
        return Task.CompletedTask;
    }

    private async Task OnWatchersChangedAsync(IReadOnlyList<Guid> userIds)
    {
        var current = _watcherRows.Select(row => row.UserId).ToHashSet();
        var next = userIds.Where(id => id != Guid.Empty).ToHashSet();
        if (current.SetEquals(next))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                foreach (var userId in next.Except(current))
                {
                    await WatcherAppService.AddAsync(TicketId, userId);
                }

                foreach (var userId in current.Except(next))
                {
                    await WatcherAppService.RemoveAsync(TicketId, userId);
                }
            }
            finally
            {
                _watcherRows = await WatcherAppService.GetListAsync(TicketId);
            }
        }, LoadingKeys.Reassign);
    }

    private Task ToggleWatchAsync() => IsWatching ? UnwatchAsync() : WatchAsync();

    private async Task WatchAsync()
    {
        _watcherRows = await WatcherAppService.WatchAsync(TicketId);
    }

    private async Task UnwatchAsync()
    {
        _watcherRows = await WatcherAppService.UnwatchAsync(TicketId);
    }

    private bool IsWatching => _watcherRows.Any(row => row.IsCurrentUser);

    private sealed class ScreenFieldRow
    {
        public string Name { get; set; } = string.Empty;

        public string Label { get; set; } = string.Empty;

        public bool IsRequired { get; set; }

        public string? Value { get; set; }
    }

    private async Task ClaimAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await TicketAppService.ClaimAsync(TicketId);
            await Message.SuccessAsync(L["Ticketing:Saved"]);
        }, LoadingKeys.Claim);
        await LoadAsync();
    }

    private async Task LoadAssignmentCandidatesAsync()
    {
        _assignmentCandidates = [];
        _selectedAgentId = string.Empty;
        _canChangeAssignee = false;
        if (_ticket == null || !TicketAssignment.CanChangeAssignee(_ticket.IsFinal, _ticket.IsCancelled))
        {
            return;
        }

        if (!await AuthorizationService.IsGrantedAsync(TicketingPermissions.Assign))
        {
            return;
        }

        _canChangeAssignee = true;
        _assignmentCandidates = await TicketAppService.GetAssignmentCandidatesAsync(TicketId);
        _selectedAgentId = _ticket.AssignedAgentId?.ToString() ?? string.Empty;
    }

    private Task OnAssigneeUserChangedAsync(Guid? userId) =>
        OnAssigneeChangedAsync(userId?.ToString());

    private async Task OnAssigneeChangedAsync(string? value)
    {
        if (_ticket == null || !Guid.TryParse(value, out var agentId) || agentId == _ticket.AssignedAgentId)
        {
            return;
        }

        _selectedAgentId = value ?? string.Empty;
        await ExecuteWithLoadingAsync(async () =>
        {
            if (_ticket.IsInitial)
            {
                await TicketAppService.AssignAsync(TicketId, agentId);
            }
            else
            {
                await TicketAppService.ReassignAsync(TicketId, agentId);
            }
        }, LoadingKeys.Reassign);
        await LoadAsync();
    }

    private ITicketLabelAppService TicketLabels => LazyGetRequiredService(ref _ticketLabels);
    private ITicketLabelAppService? _ticketLabels;

    private async Task LoadTicketTagsAsync()
    {
        var items = await TicketLabels.GetAsync(TicketId);
        _ticketTags = items.Select(item => new TagDto
        {
            Id = item.Id,
            Name = item.Name,
            Scope = TicketingConsts.TicketLabelScope
        }).ToList();
    }

    private async Task OnTicketTagsChangedAsync(IReadOnlyList<TagDto> tags)
    {
        _ticketTags = tags.ToList();
        await TicketLabels.SetNamesAsync(TicketId, new TicketLabelNamesInput
        {
            Names = _ticketTags.Select(tag => tag.Name).ToList()
        });
    }

    private async Task OnRequesterChangedAsync(Guid? userId)
    {
        if (_ticket == null || userId == _ticket.RequesterUserId)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await TicketAppService.SetRequesterAsync(TicketId, userId);
        }, LoadingKeys.Reassign);
        await LoadAsync();
    }

    private async Task OnTeamChangedAsync(Guid? organizationUnitId)
    {
        if (_ticket == null || organizationUnitId == null || organizationUnitId == _ticket.OrganizationUnitId)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await TicketAppService.ReferToOrganizationUnitAsync(TicketId, new ReferToOuInput
            {
                TargetOrganizationUnitId = organizationUnitId.Value
            });
        }, LoadingKeys.Reassign);
        await LoadAsync();
    }

    private void OpenReassign()
    {
        _selectedAgentId = _assignmentCandidates.FirstOrDefault()?.UserId.ToString() ?? string.Empty;
        _reassignOpen = true;
    }

    private async Task ConfirmReassignAsync()
    {
        if (!Guid.TryParse(_selectedAgentId, out var agentId) || _ticket == null)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            if (_ticket.IsInitial)
            {
                await TicketAppService.AssignAsync(TicketId, agentId);
            }
            else
            {
                await TicketAppService.ReassignAsync(TicketId, agentId);
            }

            _reassignOpen = false;
            await Message.SuccessAsync(L["Ticketing:Saved"]);
        }, LoadingKeys.Reassign);
        await LoadAsync();
    }

    private void OpenRefer()
    {
        _referOrganizationUnitId = null;
        _referReason = string.Empty;
        _referOpen = true;
    }

    private Task OnReferOrganizationUnitChangedAsync(Guid? organizationUnitId)
    {
        _referOrganizationUnitId = organizationUnitId;
        return Task.CompletedTask;
    }

    private async Task ConfirmReferAsync()
    {
        if (_referOrganizationUnitId is not Guid organizationUnitId || !CanConfirmRefer)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await TicketAppService.ReferToOrganizationUnitAsync(TicketId, new ReferToOuInput
            {
                TargetOrganizationUnitId = organizationUnitId,
                Reason = _referReason ?? string.Empty
            });
            _referOpen = false;
            await Message.SuccessAsync(L["Ticketing:Saved"]);
        }, LoadingKeys.Refer);
        await LoadAsync();
    }

    private async Task LoadAiAvailabilityAsync()
    {
        if (!_canUseAi)
        {
            return;
        }

        try
        {
            var availability = await AiAppService.GetAvailabilityAsync(TicketId);
            _suggestAvailable = availability.SuggestReplyAvailable;
            _triageAvailable = availability.TriageAvailable;
            _kbDraftAvailable = availability.KbDraftAvailable;
            _suggestReason = availability.SuggestReplyUnavailableReasonCode;
            _triageReason = availability.TriageUnavailableReasonCode;
            _kbDraftReason = availability.KbDraftUnavailableReasonCode;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Ticket AI availability check failed. TicketId={TicketId}", TicketId);
            _suggestAvailable = false;
            _triageAvailable = false;
            _kbDraftAvailable = false;
            _suggestReason = TicketingErrorCodes.AiFailed;
            _triageReason = TicketingErrorCodes.AiFailed;
            _kbDraftReason = TicketingErrorCodes.AiFailed;
        }
    }

    private string AiReason(string? code) =>
        string.IsNullOrWhiteSpace(code)
            ? L[TicketingErrorCodes.AiUnavailable]
            : L[code];

    private string? AiPanelReason()
    {
        if (!_suggestAvailable && !string.IsNullOrWhiteSpace(_suggestReason))
        {
            return AiReason(_suggestReason);
        }

        if (!_triageAvailable && !string.IsNullOrWhiteSpace(_triageReason))
        {
            return AiReason(_triageReason);
        }

        if (!_kbDraftAvailable && !string.IsNullOrWhiteSpace(_kbDraftReason))
        {
            return AiReason(_kbDraftReason);
        }

        return null;
    }

    private async Task SuggestReplyAsync()
    {
        if (!_suggestAvailable)
        {
            _aiSuggestion = AiReason(_suggestReason);
            _aiCitations = [];
            await Message.WarnAsync(_aiSuggestion);
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
           var result = await AiAppService.SuggestReplyAsync(TicketId);
           _aiUsedRag = result.UsedRag;
           _aiShowGrounding = true;
           _aiCitations = result.Citations ?? [];
           if (!result.Available || string.IsNullOrWhiteSpace(result.Suggestion))
           {
                _suggestAvailable = false;
                _suggestReason = result.UnavailableReasonCode;
                _aiSuggestion = AiReason(result.UnavailableReasonCode);
                await Message.WarnAsync(_aiSuggestion);
                return;
           }

           _aiSuggestion = result.Suggestion;
       }, LoadingKeys.Suggest);
    }

    private async Task SummarizeAsync()
    {
        if (!_suggestAvailable)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
           var result = await AiAppService.SummarizeAsync(TicketId);
           _aiSuggestion = result.Summary;
           _aiUsedRag = false;
           _aiShowGrounding = false;
           _aiCitations = [];
           if (!result.Available)
           {
                _suggestAvailable = false;
                _suggestReason = result.UnavailableReasonCode;
                await Message.WarnAsync(AiReason(result.UnavailableReasonCode));
           }
       }, LoadingKeys.Summarize);
    }

    private async Task TriageAsync()
    {
        if (!_triageAvailable)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
           var result = await AiAppService.TriageAsync(TicketId);
           _aiSuggestion = result.Recommendation;
           _aiUsedRag = false;
           _aiShowGrounding = false;
           _aiCitations = [];
           if (!result.Available)
           {
                _triageAvailable = false;
                _triageReason = result.UnavailableReasonCode;
                await Message.WarnAsync(AiReason(result.UnavailableReasonCode));
           }
       }, LoadingKeys.Triage);
    }

    private async Task DraftReplyAsync()
    {
        if (!_suggestAvailable)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var result = await AiAppService.DraftReplyAsync(TicketId);
            _aiSuggestion = result.Suggestion;
            _aiUsedRag = result.UsedRag;
            _aiShowGrounding = true;
            _aiCitations = result.Citations;
            if (!result.Available)
            {
                _suggestAvailable = false;
                _suggestReason = result.UnavailableReasonCode;
                await Message.WarnAsync(AiReason(result.UnavailableReasonCode));
            }
        }, LoadingKeys.DraftReply);
    }

    private async Task SuggestAssigneeAsync()
    {
        if (!_triageAvailable)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var result = await AiAppService.SuggestAssigneeAndLabelsAsync(TicketId);
            _aiSuggestion = result.Text;
            _aiUsedRag = false;
            _aiShowGrounding = false;
            _aiCitations = [];
            if (!result.Available)
            {
                _triageAvailable = false;
                _triageReason = result.UnavailableReasonCode;
                await Message.WarnAsync(AiReason(result.UnavailableReasonCode));
            }
        }, LoadingKeys.SuggestAssignee);
    }

    private async Task SplitSubtasksAsync()
    {
        if (!_suggestAvailable)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var result = await AiAppService.SplitIntoSubtasksAsync(TicketId);
            _aiSuggestion = result.Titles.Count == 0
                ? result.Draft
                : string.Join("\n", result.Titles);
            _aiUsedRag = false;
            _aiShowGrounding = false;
            _aiCitations = [];
            if (!result.Available)
            {
                _suggestAvailable = false;
                _suggestReason = result.UnavailableReasonCode;
                await Message.WarnAsync(AiReason(result.UnavailableReasonCode));
            }
        }, LoadingKeys.Split);
    }

    private async Task CreateKbDraftAsync()
    {
        if (_ticket == null)
        {
            return;
        }

        if (!_kbDraftAvailable)
        {
            await Message.WarnAsync(AiReason(_kbDraftReason));
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                var result = await KbDraftAppService.CreateKbDraftFromTicketAsync(new CreateKbDraftFromTicketInput
                {
                    TicketId = TicketId,
                    ProjectId = _ticket.ProjectId ?? Guid.Empty,
                    CategoryId = _ticket.CategoryId ?? Guid.Empty,
                    Title = _ticket.Subject
                });
                ApplyKbDraftReady(result.Content);
                await Message.SuccessAsync(L["Ticketing:KbDraftCreated"]);
            }
            catch (Volo.Abp.BusinessException ex)
            {
                _kbDraftAvailable = false;
                _kbDraftReason = ex.Code;
                throw;
            }
        }, LoadingKeys.KbDraft);
    }

    private void ApplyStoredKbDraft()
    {
        for (var index = _events.Count - 1; index >= 0; index--)
        {
            var timelineEvent = _events[index];
            if (timelineEvent.EventType != TicketEventType.KbDraftCreated)
            {
                continue;
            }

            if (timelineEvent.ExtraProperties.TryGetValue(TicketEventExtraPropertyKeys.DraftText, out var value)
                && value is string text
                && !string.IsNullOrWhiteSpace(text))
            {
                ApplyKbDraftReady(text);
                return;
            }
        }
    }

    private void ApplyKbDraftReady(string? draftText)
    {
        if (!string.IsNullOrWhiteSpace(draftText))
        {
            _aiSuggestion = draftText;
            _aiUsedRag = false;
            _aiShowGrounding = false;
            _aiCitations = [];
        }

        LoadingStates.TryRemove(LoadingKeys.KbDraft, out _);
    }

    private async Task DeleteAttachmentAsync(Guid commentId, Guid fileId)
    {
        if (!await Message.ConfirmAsync(L["AreYouSure"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await FileAppService.DeleteAsync(TicketId, commentId, fileId);
            await Message.SuccessAsync(L["Ticketing:Saved"]);
        }, $"{LoadingKeys.DeleteAttachment}-{fileId}");
        await LoadAsync();
    }

    private async Task LoadStatusHistoryAsync(bool append)
    {
        var service = StatusHistoryAppService;
        if (service == null)
        {
            if (!append)
            {
                _statusHistory = [];
                _statusHistoryTotal = 0;
            }

            return;
        }

        var page = await service.GetListAsync(new GetTicketStatusHistoryInput
        {
            TicketId = TicketId,
            SkipCount = append ? _statusHistory.Count : 0,
            MaxResultCount = StatusHistoryPageSize
        });
        _statusHistoryTotal = page.TotalCount;
        if (append)
        {
            _statusHistory.AddRange(page.Items);
        }
        else
        {
            _statusHistory = page.Items.ToList();
        }
    }

    private Task LoadMoreStatusHistoryAsync() => LoadStatusHistoryAsync(append: true);

    private string StatusName(string? name) =>
        string.IsNullOrWhiteSpace(name) ? L["Ticketing:StatusHistoryUnknownStatus"] : LocalizeStoredName(name);

    private async Task WatchHubAsync()
    {
        await LeaveHubAsync();
        var hub = TicketingHub;
        if (hub == null)
        {
            return;
        }

        _hub = hub;
        _hubHandler = OnHubTicketChangedAsync;
        hub.TicketChanged += _hubHandler;
        try
        {
            await hub.WatchTicketAsync(TicketId);
            _hubTicketId = TicketId;
            _hubWatching = true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            hub.TicketChanged -= _hubHandler;
            _hubHandler = null;
            Logger.LogDebug(exception, "Ticketing hub subscription failed for {TicketId}.", TicketId);
        }
    }

    private async Task LeaveHubAsync()
    {
        if (!_hubWatching || _hub == null)
        {
            return;
        }

        var ticketId = _hubTicketId;
        _hubWatching = false;
        if (_hubHandler != null)
        {
            _hub.TicketChanged -= _hubHandler;
            _hubHandler = null;
        }

        try
        {
            await _hub.UnwatchTicketAsync(ticketId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogDebug(exception, "Ticketing hub unsubscribe failed for {TicketId}.", ticketId);
        }
    }

    private async Task OnHubTicketChangedAsync(TicketingRealtimeEventDto change)
    {
        if (change.TicketId != TicketId)
        {
            return;
        }

        await InvokeAsync(RefreshFromHubAsync);
    }

    private async Task RefreshFromHubAsync()
    {
        try
        {
            _ticket = await TicketAppService.GetAsync(TicketId);
            _transitions = await TicketAppService.GetAvailableTransitionsAsync(TicketId) ?? [];
            await LoadStatusHistoryAsync(append: false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogDebug(exception, "Ticketing hub refresh failed for {TicketId}.", TicketId);
        }
    }

    private string FormatDate(DateTime? value) => TicketDisplayTime.Format(value, DisplayZone);

    private string FormatDate(DateTime value) => TicketDisplayTime.Format(value, DisplayZone);

    private bool IsDuePast(DateTime? dueAt) =>
        dueAt.HasValue
        && !TicketDisplayTime.IsSentinelDueDate(dueAt.Value)
        && dueAt.Value < DateTime.UtcNow
        && _ticket is { IsTerminal: false };

    private string FormatRequester(TicketDto ticket)
    {
        if (!string.IsNullOrWhiteSpace(ticket.RequesterName))
        {
            return ticket.RequesterName;
        }

        if (!string.IsNullOrWhiteSpace(ticket.RequesterContact))
        {
            return ticket.RequesterContact;
        }

        return ticket.RequesterUserId.HasValue
            ? FormatGuidShort(ticket.RequesterUserId)
            : "—";
    }

    private static string FormatGuidShort(Guid? id) =>
        id.HasValue ? id.Value.ToString("N")[..8] : "—";

    private SbColor GetPriorityColor(TicketPriority priority) => priority switch
    {
        TicketPriority.Low => SbColor.Muted,
        TicketPriority.Normal => SbColor.Info,
        TicketPriority.High => SbColor.Warning,
        TicketPriority.Urgent => SbColor.Danger,
        TicketPriority.Critical => SbColor.Danger,
        _ => SbColor.Default
    };

    private string GetPriorityText(TicketPriority priority) => L[$"TicketPriority:{priority}"];

    private SbColor GetSlaColor(TicketSlaStatus status) => status switch
    {
        TicketSlaStatus.OnTrack => SbColor.Success,
        TicketSlaStatus.AtRisk => SbColor.Warning,
        TicketSlaStatus.Breached => SbColor.Danger,
        TicketSlaStatus.Paused => SbColor.Muted,
        _ => SbColor.Default
    };

    private SbStatusType GetSlaStatusType(TicketSlaStatus status) => status switch
    {
        TicketSlaStatus.OnTrack => SbStatusType.Success,
        TicketSlaStatus.AtRisk => SbStatusType.Warning,
        TicketSlaStatus.Breached => SbStatusType.Error,
        TicketSlaStatus.Paused => SbStatusType.Neutral,
        _ => SbStatusType.Default
    };

    private string GetSlaText(TicketSlaStatus status) => L[$"TicketSlaStatus:{status}"];

    private string SlaBarWidth() => _ticket?.SlaStatus switch
    {
        TicketSlaStatus.Breached => "100%",
        TicketSlaStatus.AtRisk => "72%",
        TicketSlaStatus.Paused => "20%",
        _ => "40%"
    };

    private static string GetEventTone(TicketEventType eventType) => eventType switch
    {
        TicketEventType.Created or TicketEventType.IssueLinked or TicketEventType.IssueUnlinked => "info",
        TicketEventType.Assigned or TicketEventType.Reassigned or TicketEventType.Routed or TicketEventType.ReferredToOu => "primary",
        TicketEventType.Replied or TicketEventType.NoteAdded => "neutral",
        TicketEventType.Resolved or TicketEventType.Closed or TicketEventType.KbDraftCreated or TicketEventType.InvoicePaid => "success",
        TicketEventType.SlaAtRisk or TicketEventType.Escalated or TicketEventType.InvoiceRefunded => "warning",
        TicketEventType.SlaBreached or TicketEventType.Cancelled => "danger",
        _ => "neutral"
    };

    private string? IssueLinkCaption(TicketEventDto evt)
    {
        if (evt.EventType is not (TicketEventType.IssueLinked or TicketEventType.IssueUnlinked))
        {
            return null;
        }

        evt.ExtraProperties.TryGetValue(TicketIssueLinkEventKeys.LinkTypeKey, out var key);
        evt.ExtraProperties.TryGetValue(TicketIssueLinkEventKeys.Direction, out var direction);
        evt.ExtraProperties.TryGetValue(TicketIssueLinkEventKeys.RelationName, out var name);
        evt.ExtraProperties.TryGetValue(TicketIssueLinkEventKeys.OtherTicketNumber, out var number);
        return TicketIssueLinkCaption.Format(
            TicketIssueLinkCaption.AsText(key),
            TicketIssueLinkCaption.AsText(direction),
            TicketIssueLinkCaption.AsText(name),
            TicketIssueLinkCaption.AsText(number),
            localizationKey =>
            {
                var text = L[localizationKey];
                return text.ResourceNotFound ? null : text.Value;
            });
    }
}
