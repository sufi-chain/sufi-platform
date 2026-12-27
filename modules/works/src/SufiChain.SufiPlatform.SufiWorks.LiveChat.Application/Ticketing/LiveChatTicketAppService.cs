using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ticketing;

public class LiveChatTicketAppService : SufiApplicationService, ILiveChatTicketAppService
{
    private readonly ILiveChatSessionProfileRepository _sessionRepository;
    private readonly ILiveChatChatIntegration _chatIntegration;
    private readonly ILiveChatTicketBridge _ticketBridge;

    /// <summary>Max transcript characters folded into the ticket description.</summary>
    protected const int MaxTranscriptSummaryLength = 4000;

    public LiveChatTicketAppService(
        ILiveChatSessionProfileRepository sessionRepository,
        ILiveChatChatIntegration chatIntegration,
        ILiveChatTicketBridge ticketBridge)
    {
        _sessionRepository = sessionRepository;
        _chatIntegration = chatIntegration;
        _ticketBridge = ticketBridge;
    }

    [Authorize(LiveChatPermissions.CreateTicket)]
    public virtual async Task<CreatedTicketFromChatResult> CreateFromChatAsync(CreateTicketFromChatInput input)
    {
        if (!_ticketBridge.IsAvailable)
        {
            // Phase 10.3 — graceful degradation: no crash, clear operator message.
            return new CreatedTicketFromChatResult
            {
                IsAvailable = false,
                Created = false,
                Message = "Ticketing module is not installed."
            };
        }

        var profile = await _sessionRepository.GetAsync(input.SessionProfileId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, profile.ProjectId);

        var transcriptSummary = await BuildTranscriptSummaryAsync(profile.ChatSessionId, includeInternal: false);

        var subject = string.IsNullOrWhiteSpace(input.Subject)
            ? DeriveSubject(profile)
            : input.Subject.Trim();

        var request = new CreateTicketFromChatRequest
        {
            SessionProfileId = profile.Id,
            ChatSessionId = profile.ChatSessionId,
            ProjectId = profile.ProjectId,
            TenantId = profile.TenantId,
            VisitorDisplayName = profile.VisitorDisplayName,
            IsAnonymous = profile.IsAnonymous,
            Subject = subject,
            Notes = input.Notes,
            CategoryId = input.CategoryId,
            RequesterUserId = input.RequesterUserId ?? (profile.IsAnonymous ? null : profile.CreatorId),
            IntakeDraftId = profile.TicketIntakeDraftId,
            TranscriptSummary = transcriptSummary
        };

        return await _ticketBridge.CreateFromChatAsync(request);
    }

    [Authorize(LiveChatPermissions.CreateTicket)]
    public virtual Task<bool> IsTicketingAvailableAsync() => Task.FromResult(_ticketBridge.IsAvailable);

    /// <summary>
    /// Builds a compact plain-text transcript summary (session + recent messages). The
    /// host-side bridge decides how much of this to persist as the ticket description.
    /// </summary>
    protected virtual async Task<string> BuildTranscriptSummaryAsync(Guid chatSessionId, bool includeInternal)
    {
        var transcriptText = await _chatIntegration.ExportTranscriptAsTextAsync(
            chatSessionId,
            includeInternal: includeInternal);

        return transcriptText.Length > MaxTranscriptSummaryLength
            ? transcriptText.Substring(0, MaxTranscriptSummaryLength) + "\n…(truncated)"
            : transcriptText;
    }

    /// <summary>Operator-facing default subject when none was supplied.</summary>
    protected virtual string DeriveSubject(LiveChatSessionProfile profile)
    {
        var who = string.IsNullOrWhiteSpace(profile.VisitorDisplayName)
            ? (profile.IsAnonymous ? "Anonymous visitor" : "Visitor")
            : profile.VisitorDisplayName;

        return $"LiveChat: {who} (session {profile.ChatSessionId.ToString().Substring(0, 8)})";
    }
}
