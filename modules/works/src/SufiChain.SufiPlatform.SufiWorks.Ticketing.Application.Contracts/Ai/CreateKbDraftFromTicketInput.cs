using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;

public class CreateKbDraftFromTicketInput
{
    [Required]
    public Guid TicketId { get; set; }

    /// <summary>
    /// Optional override; when empty the ticket's project id is used.
    /// </summary>
    public Guid ProjectId { get; set; }

    /// <summary>
    /// Optional category hint for downstream KB publishing (not required for draft generation).
    /// </summary>
    public Guid CategoryId { get; set; }

    /// <summary>
    /// Optional language hint for downstream KB publishing (not required for draft generation).
    /// </summary>
    public string LanguageCode { get; set; } = string.Empty;

    public string? Title { get; set; }
}

public class KbDraftFromTicketDto
{
    /// <summary>
    /// Optional article id when a draft is linked to an existing/suggested article.
    /// Synchronous create no longer inserts a KB article; operators publish via the KB editor.
    /// </summary>
    public Guid? ArticleId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public List<TicketAiCitationDto> Citations { get; set; } = new();
}
