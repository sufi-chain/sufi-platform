using System.Net.Mime;
using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Components;

public partial class ContactImportDialog : ContactsComponentBase
{
    [Inject]
    protected IJSRuntime JsRuntime { get; set; } = default!;

    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    [Parameter]
    public EventCallback OnImported { get; set; }

    private string? _csvContent;
    private string? _fileError;
    private string? _fileName;
    private string? _fileSizeLabel;
    private ContactImportResultDto? _result;
    private ElementReference _fileInput;
    private IJSObjectReference? _importModule;
    private DotNetObjectReference<ContactImportDialog>? _self;
    private bool _importBound;

    protected static class LoadingKeys
    {
        public const string Import = "import";
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!firstRender || _importBound)
        {
            return;
        }

        _importBound = true;
        _importModule = await JsRuntime.InvokeAsync<IJSObjectReference>(
            "import",
            "./_content/SufiChain.SufiPlatform.SufiCRM.Contacts.Blazor/contact-import.js");
        _self = DotNetObjectReference.Create(this);
        await _importModule.InvokeVoidAsync("bind", _fileInput, _self, ContactsConsts.MaxImportFileBytes);
    }

    [JSInvokable]
    public Task OnCsvChosen(string name, string? text, long size)
    {
        _fileName = name;
        _fileSizeLabel = FormatSize(size);
        _result = null;
        _fileError = null;
        _csvContent = null;

        if (size > ContactsConsts.MaxImportFileBytes)
        {
            _fileError = FileTooLargeMessage();
        }
        else
        {
            _csvContent = text ?? string.Empty;
        }

        return InvokeAsync(StateHasChanged);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _self?.Dispose();
        }

        base.Dispose(disposing);
    }

    protected virtual async Task ImportAsync()
    {
        if (string.IsNullOrEmpty(_csvContent))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                _result = await ContactAppService.ImportAsync(_csvContent);
            }
            catch (AbpValidationException ex)
            {
                _result = null;
                _fileError = ex.ValidationErrors.FirstOrDefault()?.ErrorMessage ?? ex.Message;
                return;
            }

            if (_result.ImportedCount > 0)
            {
                await Message.SuccessAsync(
                    L["ContactsImported"].Value,
                    options: options => options.Blocking = true);
                await OnImported.InvokeAsync();
            }
        }, LoadingKeys.Import);
    }

    protected virtual async Task DownloadTemplateAsync()
    {
        var template = ContactCsv.BuildTemplate(key => L[key].Value);
        var bytes = Encoding.UTF8.GetBytes(template);
        var base64 = Convert.ToBase64String(bytes);
        await JsRuntime.InvokeVoidAsync("SufiBlazor.dataGrid.downloadFile", "contacts-template.csv", base64, MediaTypeNames.Text.Plain);
    }

    private string FileTooLargeMessage() =>
        L["ContactImportFileTooLarge", ContactsConsts.MaxImportFileSizeLabel];

    private static string FormatSize(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB"];
        double length = bytes;
        var order = 0;
        while (length >= 1024 && order < sizes.Length - 1)
        {
            order++;
            length /= 1024;
        }

        return $"{length:0.##} {sizes[order]}";
    }

    protected virtual async Task OnOpenChangedAsync(bool value)
    {
        Open = value;
        if (!Open)
        {
            _csvContent = null;
            _fileError = null;
            _fileName = null;
            _fileSizeLabel = null;
            _result = null;
        }
        await OpenChanged.InvokeAsync(Open);
    }

    protected virtual async Task CloseAsync()
    {
        Open = false;
        await OpenChanged.InvokeAsync(Open);
    }

    protected static int PreviewRowCount(string? csvContent)
    {
        if (string.IsNullOrWhiteSpace(csvContent))
        {
            return 0;
        }

        var lines = csvContent
            .Replace("\r\n", "\n", StringComparison.OrdinalIgnoreCase)
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);

        return Math.Max(0, lines.Length - 1);
    }
}
