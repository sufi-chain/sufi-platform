using System;
using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Chat.ETOs;

/// <summary>
/// Published when a chat attachment is uploaded and linked to a session.
/// </summary>
[Serializable]
[EventName("SufiCom.Chat.AttachmentUploaded")]
public class ChatAttachmentUploadedEto : SufiIntegrationEto
{
    /// <summary>Stored file id (FileManager).</summary>
    public Guid FileId { get; set; }

    /// <summary>Chat session the attachment belongs to.</summary>
    public Guid SessionId { get; set; }

    /// <summary>Optional message the attachment is attached to.</summary>
    public Guid? MessageId { get; set; }

    /// <summary>Original file name.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>MIME type.</summary>
    public string MimeType { get; set; } = string.Empty;

    /// <summary>Size in bytes.</summary>
    public long SizeInBytes { get; set; }

    /// <summary>Whether the upload was a voice recording.</summary>
    public bool IsVoiceRecording { get; set; }
}
