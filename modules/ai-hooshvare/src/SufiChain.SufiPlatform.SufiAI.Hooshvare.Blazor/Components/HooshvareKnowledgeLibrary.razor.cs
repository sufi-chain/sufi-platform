using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Components;

/// <summary>
/// Upload and status list for the <see cref="HooshvareRagSourceNames.HooshvareKnowledgeBase"/> source.
/// Deletes go through the hooshvare service (not the generic file browser) so vectors and derived Markdown are removed too.
/// </summary>
public partial class HooshvareKnowledgeLibrary : AIHooshvareComponentBase
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    private readonly string _headingId = "hooshvare-knowledge-" + Guid.NewGuid().ToString("N");
    private readonly HashSet<Guid> _deletingIds = new();
    private HooshvareKnowledgeLibraryDto? _library;
    private bool _loading;
    private bool _reindexing;
    private bool _reconverting;
    private bool _loadFailed;
    private Guid _loadedHooshvareId;
    private CancellationTokenSource? _pollCancellation;

    [Inject]
    protected IHooshvareKnowledgeLibraryAppService LibraryAppService { get; set; } = default!;

    [Parameter]
    public Guid HooshvareId { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        if (HooshvareId != Guid.Empty && HooshvareId != _loadedHooshvareId)
        {
            _loadedHooshvareId = HooshvareId;
            await LoadAsync();
        }
    }

    protected virtual async Task LoadAsync()
    {
        _loading = true;
        try
        {
            SetLibrary(await LibraryAppService.GetAsync(HooshvareId));
            _loadFailed = false;
        }
        catch (Exception exception)
        {
            _loadFailed = true;
            await HandleErrorAsync(exception);
        }
        finally
        {
            _loading = false;
        }
    }

    protected virtual async Task OnUploadedAsync(List<FileItemDto> files)
    {
        try
        {
            SetLibrary(await LibraryAppService.RegisterUploadsAsync(HooshvareId, new RegisterHooshvareKnowledgeUploadsInput
            {
                FileIds = files.Select(file => file.Id).ToList()
            }));
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
            await LoadAsync();
        }
    }

    protected virtual Task OnUploadFailedAsync(string error)
    {
        return Message.ErrorAsync(L["Hooshvare:KnowledgeLibraryUploadFailed", error]);
    }

    protected virtual async Task ReindexAsync()
    {
        _reindexing = true;
        try
        {
            await QueueReindexAsync(forceReconvert: false);
        }
        finally
        {
            _reindexing = false;
        }
    }

    protected virtual async Task ReconvertAsync()
    {
        if (!await Message.ConfirmAsync(L["Hooshvare:KnowledgeLibraryReconvertConfirm"]))
        {
            return;
        }

        _reconverting = true;
        try
        {
            await QueueReindexAsync(forceReconvert: true);
        }
        finally
        {
            _reconverting = false;
        }
    }

    private async Task QueueReindexAsync(bool forceReconvert)
    {
        try
        {
            var queued = await LibraryAppService.ReindexAsync(HooshvareId, forceReconvert);
            await Message.SuccessAsync(L["Hooshvare:KnowledgeLibraryReindexQueued", queued]);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected string GetLimitsHint(HooshvareKnowledgeLibraryDto library) =>
        L[
            "Hooshvare:KnowledgeLibraryLimitsHint",
            FormatSize(library.MaxFileSizeBytes),
            library.MaxVisionPagesPerPdf,
            library.MaxVisionImagesPerDocument];

    protected virtual async Task DeleteAsync(HooshvareKnowledgeFileDto file)
    {
        if (!await Message.ConfirmAsync(L["Hooshvare:KnowledgeLibraryDeleteConfirm", file.FileName]))
        {
            return;
        }

        _deletingIds.Add(file.FileId);
        try
        {
            await LibraryAppService.DeleteFileAsync(HooshvareId, file.FileId);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _deletingIds.Remove(file.FileId);
        }
    }

    protected virtual void SetLibrary(HooshvareKnowledgeLibraryDto library)
    {
        _library = library;
        if (library.Files.Any(file => file.Status is HooshvareKnowledgeFileStatus.Pending or HooshvareKnowledgeFileStatus.Processing))
        {
            StartPolling();
        }
        else
        {
            StopPolling();
        }
    }

    protected virtual void StartPolling()
    {
        if (_pollCancellation != null)
        {
            return;
        }

        _pollCancellation = new CancellationTokenSource();
        _ = PollAsync(_pollCancellation.Token);
    }

    protected virtual void StopPolling()
    {
        var pollCancellation = Interlocked.Exchange(ref _pollCancellation, null);
        DisposeCancellationSource(pollCancellation);
    }

    private async Task PollAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timer = new PeriodicTimer(PollInterval);
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                var library = await LibraryAppService.GetAsync(HooshvareId);
                await InvokeAsync(() =>
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return;
                    }

                    _library = library;
                    if (!library.Files.Any(file => file.Status is HooshvareKnowledgeFileStatus.Pending or HooshvareKnowledgeFileStatus.Processing))
                    {
                        StopPolling();
                    }

                    StateHasChanged();
                });
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    protected SbColor GetStatusColor(HooshvareKnowledgeFileStatus status) => status switch
    {
        HooshvareKnowledgeFileStatus.Indexed => SbColor.Success,
        HooshvareKnowledgeFileStatus.Failed => SbColor.Danger,
        HooshvareKnowledgeFileStatus.Processing => SbColor.Primary,
        _ => SbColor.Muted
    };

    protected string GetStatusLabel(HooshvareKnowledgeFileDto file)
    {
        var label = L["Hooshvare:KnowledgeStatus:" + file.Status].Value;
        return file.Status == HooshvareKnowledgeFileStatus.Indexed && file.ChunkCount > 0
            ? $"{label} · {L["Hooshvare:KnowledgeLibraryChunks", file.ChunkCount]}"
            : label;
    }

    protected string GetErrorText(HooshvareKnowledgeFileDto file)
    {
        var template = L[file.ErrorCode!].Value;
        return Regex.Replace(template, @"\{[A-Za-z]+\}", file.ErrorData ?? file.FileName);
    }

    protected static string FormatSize(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB" };
        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return size.ToString(unit == 0 ? "0" : "0.#", CultureInfo.CurrentCulture) + " " + units[unit];
    }

    protected static string FormatTime(DateTime? value) =>
        value?.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) ?? string.Empty;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopPolling();
        }

        base.Dispose(disposing);
    }
}
