using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.FileManager.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Attachments;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class ChatMessageAttachment : ChatPublicComponentBase
{
    [Inject]
    protected IFilePublicUrlResolver UrlResolver { get; set; } = default!;

    [Inject]
    protected IChatAttachmentReadService AttachmentReads { get; set; } = default!;

    [Parameter]
    public Guid FileId { get; set; }

    [Parameter]
    public Guid SessionId { get; set; }

    /// <summary>
    /// Anonymous LiveChat visitor token. Sent only when the circuit has no signed-in user.
    /// </summary>
    [Parameter]
    public string? VisitorToken { get; set; }

    [Parameter]
    public bool PreferVoice { get; set; }

    private ChatMessageAttachmentKind _kind = ChatMessageAttachmentKind.File;
    private bool _isLoading = true;
    private Guid _lastFileId;
    private Guid _lastSessionId;
    private bool _lastPreferVoice;
    private string? _contentUrl;
    private string? _fileName;
    private long? _fileSize;

    protected override async Task OnParametersSetAsync()
    {
        if (FileId != Guid.Empty &&
            (FileId != _lastFileId || SessionId != _lastSessionId || PreferVoice != _lastPreferVoice))
        {
            _lastFileId = FileId;
            _lastSessionId = SessionId;
            _lastPreferVoice = PreferVoice;
            await ClassifyAsync();
        }
    }

    private async Task ClassifyAsync()
    {
        if (SessionId != Guid.Empty)
        {
            await ClassifyForSessionAsync();
            return;
        }

        _contentUrl = null;
        if (PreferVoice)
        {
            _kind = ChatMessageAttachmentKind.Audio;
            _isLoading = false;
            return;
        }

        _isLoading = true;
        try
        {
            var info = await UrlResolver.GetFilePublicInfoAsync(FileId);
            if (info == null)
            {
                _kind = ChatMessageAttachmentKind.File;
                return;
            }

            if (info.IsPlayableAudio)
            {
                _kind = ChatMessageAttachmentKind.Audio;
            }
            else if (info.IsImage)
            {
                _kind = ChatMessageAttachmentKind.Image;
            }
            else if (info.IsVideo)
            {
                _kind = ChatMessageAttachmentKind.Video;
            }
            else
            {
                _kind = ChatMessageAttachmentKind.File;
            }
        }
        catch
        {
            _kind = ChatMessageAttachmentKind.File;
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task ClassifyForSessionAsync()
    {
        _isLoading = true;
        _contentUrl = null;
        _fileName = null;
        _fileSize = null;
        try
        {
            var link = await AttachmentReads.FindLinkAsync(SessionId, FileId, VisitorToken);
            _contentUrl = link?.Url;
            _fileName = string.IsNullOrWhiteSpace(link?.FileName) ? null : link!.FileName;
            _fileSize = link?.Size;
            _kind = PreferVoice && link != null
                ? ChatMessageAttachmentKind.Audio
                : KindFromMime(link?.MimeType);
        }
        catch
        {
            _contentUrl = null;
            _kind = ChatMessageAttachmentKind.File;
        }
        finally
        {
            _isLoading = false;
        }
    }

    private static ChatMessageAttachmentKind KindFromMime(string? mimeType)
    {
        if (string.IsNullOrWhiteSpace(mimeType))
        {
            return ChatMessageAttachmentKind.File;
        }

        if (mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return ChatMessageAttachmentKind.Image;
        }

        if (mimeType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
        {
            return ChatMessageAttachmentKind.Audio;
        }

        if (mimeType.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
        {
            return ChatMessageAttachmentKind.Video;
        }

        return ChatMessageAttachmentKind.File;
    }

    private enum ChatMessageAttachmentKind
    {
        File,
        Image,
        Audio,
        Video
    }
}
