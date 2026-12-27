namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;

public class TicketAiCitationDto
{
    public string DocumentId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string SourceName { get; set; } = string.Empty;
    public string Snippet { get; set; } = string.Empty;
    public float Score { get; set; }
}

public class TicketAiAvailabilityDto
{
    public bool SuggestReplyAvailable { get; set; }

    public bool TriageAvailable { get; set; }

    public bool KbDraftAvailable { get; set; }

    /// <summary>Localization code from <c>TicketingErrorCodes</c> when Suggest Reply or Summarize cannot run.</summary>
    public string? SuggestReplyUnavailableReasonCode { get; set; }

    /// <summary>Localization code from <c>TicketingErrorCodes</c> when triage cannot run.</summary>
    public string? TriageUnavailableReasonCode { get; set; }

    /// <summary>Localization code from <c>TicketingErrorCodes</c> when a KB draft cannot run.</summary>
    public string? KbDraftUnavailableReasonCode { get; set; }

    public bool AnyAvailable => SuggestReplyAvailable || TriageAvailable || KbDraftAvailable;
}

public class TicketAiSuggestionDto
{
    public bool Available { get; set; }

    /// <summary>Localization code from <c>TicketingErrorCodes</c> when <see cref="Available"/> is false.</summary>
    public string? UnavailableReasonCode { get; set; }

    public string Suggestion { get; set; } = string.Empty;
    public bool UsedRag { get; set; }
    public List<TicketAiCitationDto> Citations { get; set; } = new();
}

public class TicketAiSummaryDto
{
    public bool Available { get; set; }

    /// <summary>Localization code from <c>TicketingErrorCodes</c> when <see cref="Available"/> is false.</summary>
    public string? UnavailableReasonCode { get; set; }

    public string Summary { get; set; } = string.Empty;
}

public class TicketAiTextDto
{
    public bool Available { get; set; }
    public string? UnavailableReasonCode { get; set; }
    public string Text { get; set; } = string.Empty;
}

public class TicketAiSubtaskSplitDto
{
    public bool Available { get; set; }
    public string? UnavailableReasonCode { get; set; }
    public string Draft { get; set; } = string.Empty;
    public List<string> Titles { get; set; } = new();
}

public class TicketAiTriageDto
{
    public bool Available { get; set; }

    /// <summary>Localization code from <c>TicketingErrorCodes</c> when <see cref="Available"/> is false.</summary>
    public string? UnavailableReasonCode { get; set; }

    public string Recommendation { get; set; } = string.Empty;
}
