using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Input for getting templates optimized for lookup component
/// </summary>
public class GetTemplatesForLookupInput : PagedAndSortedResultRequestDto
{
    /// <summary>
    /// Filter by channel (optional)
    /// </summary>
    public MessageChannel? Channel { get; set; }
    
    /// <summary>
    /// Filter by culture (optional)
    /// </summary>
    public string? Culture { get; set; }
    
    /// <summary>
    /// Search in template key and description
    /// </summary>
    public string? SearchKeyword { get; set; }
}

