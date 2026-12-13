using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.FileManager;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Composer;

public class ChatComposerUploadInput
{
    [Required]
    public Guid SessionId { get; set; }

    [Required]
    [StringLength(256)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string MimeType { get; set; } = string.Empty;

    [Required]
    public byte[] Content { get; set; } = Array.Empty<byte>();

    public bool IsVoiceRecording { get; set; }

    /// <summary>
    /// Anonymous LiveChat visitor token. Required when the caller is not signed in
    /// and the session is public anonymous support.
    /// </summary>
    [StringLength(64)]
    public string? AnonymousVisitorId { get; set; }
}

public class ChatComposerTranscribeInput
{
    [Required]
    public Guid SessionId { get; set; }

    [Required]
    [StringLength(256)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string MimeType { get; set; } = string.Empty;

    [Required]
    public byte[] Content { get; set; } = Array.Empty<byte>();
}

public class ChatComposerTranscribeResultDto
{
    public string Text { get; set; } = string.Empty;
}

public interface IChatComposerUploadAppService : IApplicationService
{
    Task<FileReferenceDto> UploadAsync(ChatComposerUploadInput input);

    /// <summary>
    /// Transcribes an in-memory voice recording for an assistant session.
    /// Does not persist the audio to File Manager.
    /// </summary>
    Task<ChatComposerTranscribeResultDto> TranscribeAsync(ChatComposerTranscribeInput input);
}
