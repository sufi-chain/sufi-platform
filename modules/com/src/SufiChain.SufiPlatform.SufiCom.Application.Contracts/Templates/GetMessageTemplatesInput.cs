using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Input DTO for filtering template list
/// </summary>
public class GetMessageTemplatesInput : PagedAndSortedResultRequestDto
{
    public string? TemplateKey { get; set; }
    public string? Culture { get; set; }
    public MessageChannel? Channel { get; set; }
    public bool? IsSystem { get; set; }
    public string? SearchKeyword { get; set; }
}

