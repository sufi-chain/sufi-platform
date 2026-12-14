using System;
using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Chat.ETOs;

/// <summary>
/// Published when a chat transcript export is requested.
/// </summary>
[Serializable]
[EventName("SufiCom.Chat.TranscriptRequested")]
public class ChatTranscriptRequestedEto : SufiIntegrationEto
{
    /// <summary>Chat session to export.</summary>
    public Guid SessionId { get; set; }

    /// <summary>User who requested the export (if known).</summary>
    public Guid? RequestedByUserId { get; set; }

    /// <summary>Whether internal messages are included.</summary>
    public bool IncludeInternalMessages { get; set; }

    /// <summary>Whether conversation links are included.</summary>
    public bool IncludeLinks { get; set; }

    /// <summary>Optional range start.</summary>
    public DateTime? From { get; set; }

    /// <summary>Optional range end.</summary>
    public DateTime? To { get; set; }
}
