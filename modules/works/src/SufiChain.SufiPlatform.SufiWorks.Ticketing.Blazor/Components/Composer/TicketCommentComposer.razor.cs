using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiBlazor.Components.Conversation;
using SufiChain.SufiBlazor.Components.Maps;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.Composer;

/// <summary>
/// Ticket reply composer mirroring chat inbox attach UX:
/// paperclip menu → Photo/Video | Document | Location; labels open the OS file dialog immediately;
/// files are read via JS FileReader (not Blazor InputFile) and uploaded into the help desk attachment folder for ticket comments.
/// </summary>
public partial class TicketCommentComposer
{
    [Inject]
    protected TicketingComposerJsInterop ComposerJs { get; set; } = default!;

    private ITicketFileAppService FileAppService => LazyGetRequiredService(ref _fileAppService);
    private ITicketFileAppService? _fileAppService;

    private ITicketCommentAppService CommentAppService => LazyGetRequiredService(ref _commentAppService);
    private ITicketCommentAppService? _commentAppService;

    private ITicketPortalAppService PortalAppService => LazyGetRequiredService(ref _portalAppService);
    private ITicketPortalAppService? _portalAppService;

    [Parameter]
    public Guid TicketId { get; set; }

    [Parameter]
    public bool UsePortalApi { get; set; }

    [Parameter]
    public bool ShowInternalNoteToggle { get; set; }

    [Parameter]
    public bool AllowAttachments { get; set; } = true;

    [Parameter]
    public bool AllowLocation { get; set; } = true;

    /// <summary>
    /// Create-ticket mode: show the attach menu and keep chosen files until <see cref="CopyQueuedUploads"/>.
    /// </summary>
    [Parameter]
    public bool AttachOnly { get; set; }

    [Parameter]
    public bool IsDisabled { get; set; }

    [Parameter]
    public string? Draft { get; set; }

    [Parameter]
    public EventCallback<string?> DraftChanged { get; set; }

    [Parameter]
    public RenderFragment? OverflowActions { get; set; }

    [Parameter]
    public RenderFragment? TrailingActions { get; set; }

    [Parameter]
    public EventCallback OnSent { get; set; }

    [Parameter]
    public string? Class { get; set; }

    private readonly string _photoInputId = $"ticket-composer-photo-{Guid.NewGuid():N}";
    private readonly string _documentInputId = $"ticket-composer-doc-{Guid.NewGuid():N}";
    private readonly List<TicketPendingAttachmentDto> _pendingFiles = new();
    private readonly List<QueuedAttachment> _queued = new();
    private List<SbConversationPendingItem> _pendingUiItems = new();

    private ElementReference _shellRef;
    private ElementReference _photoInputRef;
    private ElementReference _documentInputRef;
    private string _draft = string.Empty;
    private string? _lastParentDraft;
    private bool _isInternalNote;
    private bool _isBusy;
    private bool _locationPickerOpen;
    private SbGeoPosition? _locationDraft;
    private SbGeoPosition? _pendingLocation;
    private bool _canAttachFiles;

    private bool IsInternalNote => _isInternalNote;
    private bool ShowFileAttach => AllowAttachments && _canAttachFiles;

    private bool CanSend =>
        !IsDisabled &&
        !_isBusy &&
        (!string.IsNullOrWhiteSpace(_draft) || _pendingFiles.Count > 0 || _pendingLocation != null);

    protected override async Task OnInitializedAsync()
    {
        if (UsePortalApi)
        {
            _canAttachFiles = AllowAttachments &&
                              await AuthorizationService.IsGrantedAsync(TicketingPermissions.Tickets.My);
        }
        else
        {
            _canAttachFiles = AllowAttachments &&
                              await AuthorizationService.IsGrantedAsync(TicketingPermissions.Comments.ManageAttachments);
        }
    }

    protected override void OnParametersSet()
    {
        if (Draft != _lastParentDraft)
        {
            _lastParentDraft = Draft;
            _draft = Draft ?? string.Empty;
        }
    }

    private async Task OnDraftChangedAsync(string? value)
    {
        _draft = value ?? string.Empty;
        _lastParentDraft = _draft;
        await DraftChanged.InvokeAsync(_draft);
    }

    private Task ToggleInternalNoteAsync()
    {
        _isInternalNote = !_isInternalNote;
        return Task.CompletedTask;
    }

    private Task ShareLocationAsync()
    {
        _locationDraft = _pendingLocation;
        _locationPickerOpen = true;
        return Task.CompletedTask;
    }

    private Task OnLocationDraftChangedAsync(SbGeoPosition? position)
    {
        _locationDraft = position;
        return Task.CompletedTask;
    }

    private Task HandleLocationConfirmedAsync(SbGeoPosition position)
    {
        _pendingLocation = position;
        _locationDraft = position;
        _locationPickerOpen = false;
        SyncPendingUi();
        return Task.CompletedTask;
    }

    private async Task OnPhotoInputChangedAsync(ChangeEventArgs _)
    {
        await UploadFromInputAsync(_photoInputRef);
    }

    private async Task OnDocumentInputChangedAsync(ChangeEventArgs _)
    {
        await UploadFromInputAsync(_documentInputRef);
    }

    private async Task UploadFromInputAsync(ElementReference inputRef)
    {
        if (!ShowFileAttach || (TicketId == Guid.Empty && !AttachOnly))
        {
            await Message.ErrorAsync(L["Ticketing:AttachmentNotReceived"]);
            return;
        }

        _isBusy = true;
        try
        {
            var files = await ComposerJs.ReadInputFilesAsync(inputRef);
            if (files.Length == 0)
            {
                await Message.ErrorAsync(L["Ticketing:AttachmentNotReceived"]);
                return;
            }

            foreach (var file in files)
            {
                if (_pendingFiles.Count >= TicketingConsts.DefaultMaxCommentAttachmentCount)
                {
                    await Message.ErrorAsync(L[TicketingErrorCodes.CommentAttachmentLimitExceeded]);
                    break;
                }

                var mimeType = TicketAttachmentTypePolicy.RequireMime(file.Name, file.Type);
                byte[] bytes;
                try
                {
                    bytes = Convert.FromBase64String(file.Base64);
                }
                catch (FormatException)
                {
                    await Message.ErrorAsync(L["Ticketing:AttachmentNotReceived"]);
                    return;
                }

                if (bytes.Length == 0)
                {
                    await Message.ErrorAsync(L["Ticketing:AttachmentNotReceived"]);
                    return;
                }

                if (TicketId == Guid.Empty)
                {
                    var localId = Guid.NewGuid();
                    _queued.Add(new QueuedAttachment(localId, file.Name, mimeType, bytes));
                    _pendingFiles.Add(new TicketPendingAttachmentDto
                    {
                        FileId = localId,
                        FileName = file.Name,
                        FileSize = bytes.Length,
                        MimeType = mimeType
                    });
                    continue;
                }

                var result = await FileAppService.UploadPendingAsync(new TicketComposerUploadInput
                {
                    TicketId = TicketId,
                    FileName = file.Name,
                    MimeType = mimeType,
                    Content = bytes
                });

                if (_pendingFiles.All(x => x.FileId != result.FileId))
                {
                    _pendingFiles.Add(result);
                }
            }

            SyncPendingUi();
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Ticket attachment could not be added.");
            await ShowComposerErrorAsync(ex);
        }
        finally
        {
            _isBusy = false;
        }
    }

    /// <summary>
    /// Files chosen before a ticket id exists. Portal create sends these with the ticket
    /// so the blobs and the ticket row share one unit of work.
    /// </summary>
    public List<CreateMyTicketAttachmentInput> CopyQueuedUploads()
    {
        return _queued.Select(file => new CreateMyTicketAttachmentInput
        {
            FileName = file.Name,
            MimeType = file.MimeType,
            Content = file.Content
        }).ToList();
    }

    /// <summary>
    /// Uploads files chosen on the create form and posts them as the first reply.
    /// </summary>
    public async Task FlushQueuedAsync(Guid ticketId)
    {
        if (_queued.Count == 0 || ticketId == Guid.Empty)
        {
            return;
        }

        var uploaded = new List<TicketPendingAttachmentDto>();
        var capped = _queued.Take(TicketingConsts.DefaultMaxCommentAttachmentCount).ToList();
        if (capped.Count < _queued.Count)
        {
            await Message.ErrorAsync(L[TicketingErrorCodes.CommentAttachmentLimitExceeded]);
        }

        foreach (var file in capped)
        {
            uploaded.Add(await FileAppService.UploadPendingAsync(new TicketComposerUploadInput
            {
                TicketId = ticketId,
                FileName = file.Name,
                MimeType = file.MimeType,
                Content = file.Content
            }));
        }

        await PortalAppService.ReplyAsync(ticketId, new AddCommentInput
        {
            Body = uploaded[0].FileName,
            AttachmentFileIds = uploaded.Select(file => file.FileId).ToList(),
            KnownAttachments = uploaded
        });

        _queued.Clear();
        _pendingFiles.Clear();
        SyncPendingUi();
    }

    private Task OnRemovePendingAsync(SbConversationPendingItem item)
    {
        if (item.Id.StartsWith("loc:", StringComparison.Ordinal))
        {
            _pendingLocation = null;
        }
        else if (Guid.TryParse(item.Id, out var fileId))
        {
            _pendingFiles.RemoveAll(f => f.FileId == fileId);
            _queued.RemoveAll(f => f.Id == fileId);
        }

        SyncPendingUi();
        return Task.CompletedTask;
    }

    private async Task OnShellSendAsync(SbConversationSendRequest request)
    {
        await SendAsync(request.Body);
    }

    private async Task SendAsync(string? bodyFromComposer)
    {
        if (!CanSend)
        {
            return;
        }

        var body = (bodyFromComposer ?? _draft)?.Trim() ?? string.Empty;
        if (_pendingLocation != null)
        {
            var locationBlock = FormatLocationBody(_pendingLocation);
            body = string.IsNullOrWhiteSpace(body)
                ? locationBlock
                : $"{body}{Environment.NewLine}{Environment.NewLine}{locationBlock}";
        }

       if (string.IsNullOrWhiteSpace(body) && _pendingFiles.Count == 0)
       {
            await Message.ErrorAsync(L[TicketingErrorCodes.CommentBodyRequired]);
           return;
       }

        if (string.IsNullOrWhiteSpace(body))
        {
            body = _pendingFiles[0].FileName;
        }

        _isBusy = true;
        try
        {
            var input = new AddCommentInput
            {
                Body = body,
                IsInternalNote = _isInternalNote,
                AttachmentFileIds = _pendingFiles.Select(f => f.FileId).ToList(),
                KnownAttachments = _pendingFiles.ToList()
            };

            if (UsePortalApi)
            {
                await PortalAppService.ReplyAsync(TicketId, input);
            }
            else if (_isInternalNote)
            {
                await CommentAppService.AddInternalNoteAsync(TicketId, input);
            }
            else
            {
                await CommentAppService.AddReplyAsync(TicketId, input);
            }

            // Clear local draft first; keep _lastParentDraft aligned so a parent re-render
            // cannot resurrect the old Draft value via OnParametersSet.
            _draft = string.Empty;
            _lastParentDraft = string.Empty;
            _isInternalNote = false;
            _pendingFiles.Clear();
            _pendingLocation = null;
            SyncPendingUi();

            if (DraftChanged.HasDelegate)
            {
                await DraftChanged.InvokeAsync(_draft);
            }

            // Parent refresh/success must be last — it can remount siblings; never touch
            // OwningComponentBase services after OnSent.
            if (OnSent.HasDelegate)
            {
                await OnSent.InvokeAsync();
            }
        }
        catch (ObjectDisposedException)
        {
            // Component was torn down during send (e.g. parent AuthorizeView remount).
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Ticket comment could not be sent.");
            await ShowComposerErrorAsync(ex);
            // Rethrow so SbConversationComposer does not clear the draft after a failed send.
            throw;
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async Task ShowComposerErrorAsync(Exception exception)
    {
        try
        {
            await HandleErrorAsync(exception);
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private void SyncPendingUi()
    {
        _pendingUiItems = _pendingFiles
            .Select(file => new SbConversationPendingItem
            {
                Id = file.FileId.ToString("D"),
                Kind = SbConversationPendingKind.Attachment,
                Label = file.FileName,
                Icon = file.MimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ? "image" : "paperclip"
            })
            .ToList();

        if (_pendingLocation != null)
        {
            var label = string.IsNullOrWhiteSpace(_pendingLocation.Label)
                ? L["Ticketing:LocationShared"].Value
                : _pendingLocation.Label!;

            _pendingUiItems.Add(new SbConversationPendingItem
            {
                Id = $"loc:{_pendingLocation.Latitude:F5},{_pendingLocation.Longitude:F5}",
                Kind = SbConversationPendingKind.Attachment,
                Label = label,
                Icon = "pin"
            });
        }
    }

    private static string FormatLocationBody(SbGeoPosition position) =>
        TicketLocationBody.Format(position);

    private sealed record QueuedAttachment(Guid Id, string Name, string MimeType, byte[] Content);
}
