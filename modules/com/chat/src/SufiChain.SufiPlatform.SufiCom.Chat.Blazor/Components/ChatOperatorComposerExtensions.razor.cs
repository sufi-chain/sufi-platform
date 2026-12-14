using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.FileManager.Blazor.Components.Gallery;
using SufiChain.SufiPlatform.FileManager.FileItems;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Components;

public partial class ChatOperatorComposerExtensions : ChatComponentBase
{
    protected IChatOperatorHooshvareAppService HooshvareAppService => LazyGetRequiredService(ref _hooshvareAppService);
    private IChatOperatorHooshvareAppService? _hooshvareAppService;

    [Parameter]
    public Guid? SessionId { get; set; }

    [Parameter]
    public ChatComposerCapabilitiesDto? Capabilities { get; set; }

    [Parameter]
    public string DraftText { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> DraftTextChanged { get; set; }

    /// <summary>Live draft from <see cref="ChatComposer"/> (preferred over <see cref="DraftText"/>).</summary>
    [CascadingParameter(Name = ChatComposerCascadingValues.Draft)]
    private string? CascadedDraft { get; set; }

    [Parameter]
    public EventCallback<IReadOnlyList<Guid>> AttachmentFileIdsChanged { get; set; }

    private FileSelector? _fileSelector;

    private bool _galleryOpen;

    private bool _hooshvareOpen;

    private ChatOperatorHooshvareOperation _operation = ChatOperatorHooshvareOperation.Rewrite;

    private string? _prompt;

    protected bool IsBusy { get; set; }

    protected Task ToggleGalleryAsync()
    {
        _galleryOpen = !_galleryOpen;
        return Task.CompletedTask;
    }

    protected Task ToggleHooshvareAsync()
    {
        _hooshvareOpen = !_hooshvareOpen;
        return Task.CompletedTask;
    }

    protected async Task OpenGalleryAsync()
    {
        _galleryOpen = false;

        if (_fileSelector != null)
        {
            await _fileSelector.ShowAsync();
        }
    }

    protected async Task OnGalleryFilesSelectedAsync(List<FileItemDto> files)
    {
        if (files.Count == 0)
        {
            return;
        }

        await AttachmentFileIdsChanged.InvokeAsync(files.Select(file => file.Id).ToList());
        await Message.SuccessAsync(L["Composer:GallerySelected", files.Count]);
    }

    protected async Task RunHooshvareAsync()
    {
        if (!SessionId.HasValue)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await HooshvareAppService.AssistAsync(new ChatOperatorHooshvareInput
            {
                SessionId = SessionId.Value,
                DraftText = CascadedDraft ?? DraftText,
                Prompt = _prompt,
                Operation = _operation
            });

            await DraftTextChanged.InvokeAsync(result.SuggestedText);
            await Message.SuccessAsync(L["Composer:AiCompleted"]);
            _hooshvareOpen = false;
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
