using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

/// <summary>
/// Read-only admin drawer. Chat is not persisted. Each turn sends the host page context.
/// </summary>
public partial class ReadOnlyHooshvareDrawer
{
    private IDisposable? _globalLauncher;
    [Parameter, EditorRequired] public string HooshvareKey { get; set; } = string.Empty;
    [Parameter] public string Title { get; set; } = string.Empty;
    [Parameter] public string? EmptyText { get; set; }
    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    [Parameter] public Func<IReadOnlyDictionary<string, string>>? ContextProvider { get; set; }

    [Inject] protected IServiceProvider Services { get; set; } = default!;
    protected IHooshvareCatalogAppService? Catalog => Services.GetService<IHooshvareCatalogAppService>();
    protected IHooshvareRuntimeAppService? Runtime => Services.GetService<IHooshvareRuntimeAppService>();
    [Inject] new IStringLocalizerFactory StringLocalizerFactory { get; set; } = default!;

    protected ChatMessengerState MessengerState { get; } = new();
    // Hidden until the catalog confirms the definition is enabled. A disabled
    // hooshvare must not leave its dock button on the host page.
    protected bool IsAvailable { get; set; }
    protected string? UnavailableMessage { get; set; }
    protected string? ConfiguredWorkspaceName { get; set; }
    protected IReadOnlyList<string> ShortcutPrompts { get; set; } = [];
    protected bool HasActiveConversation => MessengerState.Messages.Count > 0;

    private Guid? _resolvedHooshvareId;
    private Guid _resolvedWorkspaceId;
    private bool _loading;
    private bool _loaded;

    protected override void OnInitialized()
    {
        _globalLauncher = AiLauncherSuppression.Begin(ScopedServices);
    }

    protected override async Task OnInitializedAsync()
    {
        await EnsureAvailabilityAsync();
    }

    protected override async Task OnParametersSetAsync()
    {
        if (!_loaded)
        {
            await EnsureAvailabilityAsync();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _globalLauncher?.Dispose();
        }

        base.Dispose(disposing);
    }

    private async Task OnOpenChangedAsync(bool open)
    {
        Open = open;
        await OpenChanged.InvokeAsync(open);
        if (open)
        {
            await EnsureAvailabilityAsync();
        }
    }

    private Task OnShortcutSelectedAsync(string shortcut)
    {
        MessengerState.DraftMessage = shortcut;
        MessengerState.NotifyStateChanged();
        return InvokeAsync(StateHasChanged);
    }

    private async Task OnSendMessageAsync(ChatComposerSendRequest request)
    {
        if (!IsAvailable || _loading || Runtime is null || string.IsNullOrWhiteSpace(request.Body) || !_resolvedHooshvareId.HasValue)
        {
            return;
        }

        var prompt = request.Body.Trim();
        var history = MessengerState.Messages
            .Select(message => new HooshvareChatMessageDto
            {
                Role = message.SenderKind == ChatMessageSenderKind.Assistant ? "assistant" : "user",
                Content = message.Body
            })
            .ToList();
        var context = ContextProvider?.Invoke() ?? new Dictionary<string, string>();
        var userMessage = AddLocalMessage(prompt, ChatMessageSenderKind.Operator);
        MessengerState.ClearDraft();
        MessengerState.IsSendingMessage = true;
        MessengerState.IsWaitingForAiResponse = true;
        MessengerState.NotifyStateChanged();
        _loading = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            var result = await Runtime.SendAsync(new HooshvareRuntimeRequestDto
            {
                HooshvareId = _resolvedHooshvareId.Value,
                Message = prompt,
                ConversationHistory = history,
                MetadataJson = HooshvareRequestContextMetadata.BuildJson(context),
                PersistChatSession = false
            });

            if (!string.IsNullOrWhiteSpace(result.WorkspaceName))
            {
                ConfiguredWorkspaceName = result.WorkspaceName;
            }

            AddLocalMessage(
                string.IsNullOrWhiteSpace(result.Message) ? EmptyText ?? string.Empty : result.Message,
                ChatMessageSenderKind.Assistant);
            MessengerState.IsWaitingForAiResponse = false;
        }
        catch (Exception)
        {
            MessengerState.Messages.Remove(userMessage);
            MessengerState.DraftMessage = request.Body;
            MessengerState.IsWaitingForAiResponse = false;
            UnavailableMessage = EmptyText;
        }
        finally
        {
            _loading = false;
            MessengerState.IsSendingMessage = false;
            MessengerState.NotifyStateChanged();
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task EnsureAvailabilityAsync()
    {
        if (_loaded || string.IsNullOrWhiteSpace(HooshvareKey))
        {
            return;
        }

        if (Catalog is null)
        {
            IsAvailable = false;
            UnavailableMessage = EmptyText;
            _loaded = true;
            return;
        }

        try
        {
            var hooshvare = await Catalog.GetByKeyAsync(HooshvareKey);
            _resolvedHooshvareId = hooshvare.Id;
            _resolvedWorkspaceId = hooshvare.WorkspaceId;
            ConfiguredWorkspaceName = string.IsNullOrWhiteSpace(hooshvare.WorkspaceName) ? null : hooshvare.WorkspaceName;
            if (string.IsNullOrWhiteSpace(Title))
            {
                Title = hooshvare.DisplayName;
            }

            ShortcutPrompts = HooshvareShortcutPromptsDocument
                .Resolve(hooshvare.ShortcutPromptsJson, CultureInfo.CurrentUICulture.Name, StringLocalizerFactory)
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .ToList();
            IsAvailable = true;
            UnavailableMessage = null;
            _loaded = true;
        }
        catch (Exception)
        {
            IsAvailable = false;
            UnavailableMessage = EmptyText;
            _loaded = true;
        }
    }

    private ChatMessageDto AddLocalMessage(string body, ChatMessageSenderKind senderKind)
    {
        var message = new ChatMessageDto
        {
            Id = Guid.NewGuid(),
            Body = body,
            SenderKind = senderKind,
            CreationTime = DateTime.UtcNow
        };
        MessengerState.Messages.Add(message);
        return message;
    }
}
