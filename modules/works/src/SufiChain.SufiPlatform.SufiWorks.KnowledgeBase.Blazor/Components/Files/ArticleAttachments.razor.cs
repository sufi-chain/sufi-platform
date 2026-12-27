using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;
using SufiChain.SufiPlatform.FileManager.FileItems;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Components.Files;

public partial class ArticleAttachments
{
    [Inject]
    protected IKBFileAppService FileAppService { get; set; } = default!;

    [Parameter]
    public Guid ArticleId { get; set; }

    [Parameter]
    public string? ProjectKey { get; set; }

    [Parameter]
    public List<KBArticleAttachmentDto> Attachments { get; set; } = new();

    [Parameter]
    public EventCallback<List<KBArticleAttachmentDto>> AttachmentsChanged { get; set; }

    [Parameter]
    public EventCallback<string> OnInsertMarkdown { get; set; }

    private List<KBArticleAttachmentDto> _attachments = new();
    private bool _uploadDialogOpen;

    protected override void OnParametersSet()
    {
        _attachments = Attachments ?? new List<KBArticleAttachmentDto>();
    }

    protected virtual Task OpenUploadDialogAsync()
    {
        _uploadDialogOpen = true;
        return Task.CompletedTask;
    }

    protected virtual Task CloseUploadDialogAsync()
    {
        _uploadDialogOpen = false;
        return Task.CompletedTask;
    }

    protected virtual Task OnUploadDialogOpenChangedAsync(bool value)
    {
        _uploadDialogOpen = value;
        return Task.CompletedTask;
    }

    protected virtual async Task OnFilesUploadedAsync(List<FileItemDto> files)
    {
        foreach (var file in files)
        {
            await ExecuteWithLoadingAsync(async () =>
            {
                var attachment = await FileAppService.AttachExistingAsync(new KBFileAttachExistingInput
                {
                    ArticleId = ArticleId,
                    FileId = file.Id
                });

                _attachments.Add(attachment);
                await AttachmentsChanged.InvokeAsync(_attachments);
                await Message.SuccessAsync(L["KnowledgeBase:FileUploaded"]);
            }, $"upload-{file.Id}");
        }

        await CloseUploadDialogAsync();
    }

    protected virtual Task OnFileUploadFailedAsync(string error)
    {
        return Message.ErrorAsync(error);
    }

    protected virtual Task InsertMarkdownAsync(KBArticleAttachmentDto attachment)
    {
        var url = string.IsNullOrWhiteSpace(attachment.Url) ? attachment.FileName : attachment.Url;
        var markdown = IsImage(attachment.MimeType)
            ? $"![{attachment.FileName}]({url})"
            : $"[{attachment.FileName}]({url})";
        return OnInsertMarkdown.InvokeAsync(markdown);
    }

    protected virtual async Task DeleteAttachmentAsync(Guid fileId)
    {
        var confirmed = await Message.ConfirmAsync(L["AreYouSure"]);
        if (!confirmed)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await FileAppService.DeleteAsync(ArticleId, fileId);
            _attachments.RemoveAll(x => x.FileId == fileId);
            await AttachmentsChanged.InvokeAsync(_attachments);
            await Message.SuccessAsync(L["KnowledgeBase:AttachmentDeleted"]);
        }, $"delete-{fileId}");
    }

    protected virtual string GetFileIcon(string mimeType)
    {
        if (mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return "image";
        }

        if (mimeType.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
        {
            return "video";
        }

        if (mimeType.Contains("pdf", StringComparison.OrdinalIgnoreCase))
        {
            return "file-text";
        }

        return "file";
    }

    protected virtual bool IsImage(string mimeType)
    {
        return mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
    }

    protected virtual string FormatFileSize(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024.0:0.#} KB";
        }

        return $"{bytes / 1024.0 / 1024.0:0.#} MB";
    }
}
