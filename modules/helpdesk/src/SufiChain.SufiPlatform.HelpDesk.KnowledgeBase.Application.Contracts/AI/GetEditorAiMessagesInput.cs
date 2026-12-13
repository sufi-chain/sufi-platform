using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;

public class GetEditorAiMessagesInput : PagedAndSortedResultRequestDto
{
    [Required]
    public Guid SessionId { get; set; }
}
