using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.FileManager.Blazor.Components.Gallery;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Files;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Components.Files;

public partial class FileImportDialog
{
    [Inject]
    protected IKBFileImportService FileImportService { get; set; } = default!;

    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    [Parameter]
    public EventCallback<KBImportedFileDto> OnImported { get; set; }

    [Parameter]
    public string? ProjectKey { get; set; }

    private KBImportedFileDto? _importedFile;
    private FileSelector? _fileSelector;

    protected virtual async Task OnOpenChangedAsync(bool value)
    {
        Open = value;
        if (!Open)
        {
            _importedFile = null;
        }

        await OpenChanged.InvokeAsync(Open);
    }

    protected static class LoadingKeys
    {
        public const string Import = "import";
    }

    protected virtual async Task OpenFileManagerSelectorAsync()
    {
        if (_fileSelector == null)
        {
            return;
        }

        await _fileSelector.ShowAsync();
    }

    protected virtual Task OnFileManagerSelectedAsync(List<FileItemDto> files)
    {
        return ImportFromFileItemsAsync(files);
    }

    protected virtual Task OnFileUploadedAsync(List<FileItemDto> files)
    {
        return ImportFromFileItemsAsync(files);
    }

    protected virtual async Task ImportFromFileItemsAsync(List<FileItemDto> files)
    {
        if (files.Count == 0)
        {
            return;
        }

        var file = files[0];

        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                var markdown = await FileImportService.ConvertToMarkdownAsync(file.Id);
                _importedFile = new KBImportedFileDto
                {
                    FileId = file.Id,
                    FileName = file.OriginalName,
                    MimeType = file.MimeType,
                    FileSize = file.Size,
                    Markdown = markdown
                };
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Knowledge base file import failed.");
                await Message.ErrorAsync(L["FileImportFailed"]);
                return;
            }

            await InvokeAsync(StateHasChanged);
        }, LoadingKeys.Import);
    }

    protected virtual Task OnFileUploadFailedAsync(string error)
    {
        return Message.ErrorAsync(error);
    }

    protected virtual async Task ImportDraftAsync()
    {
        if (_importedFile == null)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await OnImported.InvokeAsync(_importedFile);
            await Message.SuccessAsync(L["KnowledgeBase:ImportSuccess"]);
            await CloseAsync();
        }, LoadingKeys.Import);
    }

    protected virtual async Task ResetAsync()
    {
        _importedFile = null;
        await InvokeAsync(StateHasChanged);
    }

    protected virtual async Task CloseAsync()
    {
        _importedFile = null;
        Open = false;
        await OpenChanged.InvokeAsync(Open);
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
