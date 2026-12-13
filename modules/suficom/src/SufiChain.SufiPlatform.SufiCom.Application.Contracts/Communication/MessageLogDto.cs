using System;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Unified message log DTO for all message types (SMS, Voice, Email, etc.)
/// </summary>
public class MessageLogDto : ExtensibleEntityDto<Guid>
{
    /// <summary>
    /// Tenant ID
    /// </summary>
    public Guid? TenantId { get; set; }
    
    /// <summary>
    /// Message type (SMS, Voice, Email, etc.)
    /// </summary>
    public MessageType MessageType { get; set; }
    
    /// <summary>
    /// Recipient phone number or contact identifier
    /// </summary>
    public string Phone { get; set; } = string.Empty;
    
    /// <summary>
    /// Message content (original or rendered)
    /// </summary>
    public string Content { get; set; } = string.Empty;
    
    /// <summary>
    /// Template key used (if any)
    /// </summary>
    public string? TemplateKey { get; set; }
    
    /// <summary>
    /// Provider code that sent the message
    /// </summary>
    public string ProviderCode { get; set; } = string.Empty;
    
    /// <summary>
    /// External message ID from provider
    /// </summary>
    public string? ExternalId { get; set; }
    
    /// <summary>
    /// Current delivery state
    /// </summary>
    public DeliveryState State { get; set; }
    
    /// <summary>
    /// Message priority
    /// </summary>
    public MessagePriority Priority { get; set; }
    
    /// <summary>
    /// Time when log was created
    /// </summary>
    public DateTime CreationTime { get; set; }
    
    /// <summary>
    /// Time when message was sent to provider
    /// </summary>
    public DateTime? SentAt { get; set; }
    
    /// <summary>
    /// Time when message was delivered
    /// </summary>
    public DateTime? DeliveredAt { get; set; }
    
    /// <summary>
    /// Failure reason (if failed)
    /// </summary>
    public string? FailureReason { get; set; }

    /// <summary>Stable code for the failure. The log page localizes this and falls back to <see cref="FailureReason"/>.</summary>
    public string? FailureCode { get; set; }
    
    // Voice-specific properties
    
    /// <summary>
    /// Number of times to repeat the message (Voice only)
    /// </summary>
    public int? RepeatCount { get; set; }
    
    /// <summary>
    /// Call duration in seconds (Voice only)
    /// </summary>
    public int? DurationSeconds { get; set; }
}
