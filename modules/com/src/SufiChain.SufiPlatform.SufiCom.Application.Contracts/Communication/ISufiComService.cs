using System;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Generic communication service interface - ZERO business domain knowledge
/// This is the main public interface that all modules use to send messages
/// Communication has no knowledge of queues, invoices, customers, or any business concepts
/// </summary>
public interface ISufiComService :  IApplicationService
{
    /// <summary>
    /// Send SMS message using configured provider
    /// </summary>
    /// <param name="message">Generic SMS message object</param>
    /// <returns>Message ID for tracking</returns>
    [RemoteService(false)]
    Task<Guid> SendSmsAsync(SmsMessage message);
    
    /// <summary>
    /// Send voice call message (TTS) using configured provider
    /// </summary>
    /// <param name="message">Generic voice call message object</param>
    /// <returns>Message ID for tracking</returns>
    [RemoteService(false)]
    Task<Guid> SendVoiceCallAsync(VoiceCallMessage message);
    
    /// <summary>
    /// Get delivery status of a message
    /// </summary>
    /// <param name="messageId">Message ID</param>
    /// <returns>Current delivery status</returns>
    Task<MessageDeliveryStatus> GetDeliveryStatusAsync(Guid messageId);
}

