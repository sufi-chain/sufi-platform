using System;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Input DTO for querying message logs with comprehensive filtering
/// </summary>
public class GetMessageLogsInput : PagedAndSortedResultRequestDto
{
    /// <summary>
    /// Filter by message type (null for all types)
    /// </summary>
    public MessageType? MessageType { get; set; }
    
    /// <summary>
    /// Filter by delivery state
    /// </summary>
    public DeliveryState? State { get; set; }
    
    /// <summary>
    /// Filter by message priority
    /// </summary>
    public MessagePriority? Priority { get; set; }
    
    /// <summary>
    /// Filter by date range - start date
    /// </summary>
    public DateTime? StartDate { get; set; }
    
    /// <summary>
    /// Filter by date range - end date
    /// </summary>
    public DateTime? EndDate { get; set; }
    
    /// <summary>
    /// Search by phone number (partial match)
    /// </summary>
    public string? Phone { get; set; }
    
    /// <summary>
    /// Filter by provider code
    /// </summary>
    public string? ProviderCode { get; set; }
    
    /// <summary>
    /// Filter by template key
    /// </summary>
    public string? TemplateKey { get; set; }
    
    /// <summary>
    /// Search by external ID
    /// </summary>
    public string? ExternalId { get; set; }
    
    /// <summary>
    /// Search in message content (partial match)
    /// </summary>
    public string? ContentSearch { get; set; }
    
    /// <summary>
    /// Filter by tenant ID (admin only)
    /// </summary>
    public Guid? TenantId { get; set; }
}

