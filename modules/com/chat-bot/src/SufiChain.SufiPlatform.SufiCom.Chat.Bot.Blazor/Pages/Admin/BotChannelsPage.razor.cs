using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor.Pages.Admin;

public partial class BotChannelsPage
{
    [Inject]
    protected IBotChannelBindingAppService Bindings { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    [Inject]
    protected IJSRuntime Js { get; set; } = default!;

    [Parameter]
    public Guid BotId { get; set; }

    private readonly List<BotChannelBindingDto> _bindings = new();
    private readonly BotChannelBindingForm _form = new();
    private Guid? _loadedFor;
    private bool _bindingKeyError;
    private bool _webhookUrlMissing;

    protected override async Task OnParametersSetAsync()
    {
        if (_loadedFor == BotId)
        {
            return;
        }

        _loadedFor = BotId;
        await ReloadAsync();
    }

    protected void Back() => Navigation.NavigateTo($"/panel/admin/communications/chat-bot/bots/{BotId}");

    protected string BotUrl(string bindingKey) => BotVisitorLinks.Absolute(Navigation.BaseUri, "/bot/" + bindingKey);

    protected string HelpUrl(string bindingKey) => BotVisitorLinks.Absolute(Navigation.BaseUri, "/help/" + bindingKey);

    protected string HostCaption =>
        BotVisitorLinks.HasHost(Navigation.BaseUri)
            ? L["Binding:HostCaption", Navigation.BaseUri.TrimEnd('/')]
            : L["Binding:RelativeFallback"];

    protected async Task CopyAsync(string url)
    {
        await Js.InvokeVoidAsync("navigator.clipboard.writeText", url);
    }

    protected Task OnChannelChanged(BotChannelType value)
    {
        _form.Channel = value;
        return Task.CompletedTask;
    }

    protected Task OnPresentationChanged(BotPresentation value)
    {
        _form.Presentation = value;
        return Task.CompletedTask;
    }

    protected void BeginEdit(BotChannelBindingDto binding)
    {
        _form.BeginEdit(binding.Id, binding.BindingKey, binding.ChannelType, binding.Presentation, binding.IsEnabled);
    }

    protected void CancelEdit() => _form.Cancel();

    protected bool SaveDisabled => IsOperationLoading("binding-save");

    protected async Task SetEnabledAsync(BotChannelBindingDto binding, bool enabled)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var saved = await Bindings.UpdateAsync(binding.Id, new UpdateBotChannelBindingInput
            {
                BindingKey = binding.BindingKey,
                ChannelType = binding.ChannelType,
                Presentation = binding.Presentation,
                IsEnabled = enabled
            });
            _webhookUrlMissing = saved.WebhookUrlMissing;
            await ReloadAsync();
        }, "binding-enabled");
    }

    protected async Task DeleteAsync(BotChannelBindingDto binding)
    {
        if (!await Message.ConfirmAsync(L["Binding:DeleteConfirm"]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await Bindings.DeleteAsync(binding.Id);
            await ReloadAsync();
        }, "binding-delete");
    }

    protected async Task RegisterWebhookAsync(BotChannelBindingDto binding)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var saved = await Bindings.RegisterWebhookAsync(binding.Id);
            _webhookUrlMissing = saved.WebhookUrlMissing;
            if (saved.WebhookUrlInvalid)
            {
                await Notify.ErrorAsync(L["Binding:WebhookUrlInvalid"]);
            }
            else if (saved.WebhookUrlMissing)
            {
                await Notify.WarnAsync(L["Binding:WebhookNotRegistered"]);
            }
            else
            {
                await Notify.SuccessAsync(L["Binding:WebhookRegistered"]);
            }
        }, "binding-webhook");
    }

    protected async Task SaveAsync()
    {
        if (!RequireBindingKey())
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            BotChannelBindingDto saved;
            if (_form.ShouldCreate)
            {
                saved = await Bindings.CreateAsync(new CreateBotChannelBindingInput
                {
                    BotDefinitionId = BotId,
                    BindingKey = _form.Key.Trim(),
                    ChannelType = _form.Channel,
                    Presentation = _form.Presentation,
                    Secret = string.IsNullOrWhiteSpace(_form.Secret) ? null : _form.Secret,
                    BotToken = TokenOrNull(),
                    IsEnabled = _form.Enabled
                });
            }
            else
            {
                saved = await Bindings.UpdateAsync(_form.EditingId!.Value, new UpdateBotChannelBindingInput
                {
                    BindingKey = _form.Key.Trim(),
                    ChannelType = _form.Channel,
                    Presentation = _form.Presentation,
                    Secret = string.IsNullOrWhiteSpace(_form.Secret) ? null : _form.Secret,
                    BotToken = TokenOrNull(),
                    IsEnabled = _form.Enabled
                });
            }

            _webhookUrlMissing = saved.WebhookUrlMissing;
            _form.CompleteSave();
            await ReloadAsync();
        }, "binding-save");
    }

    private bool RequireBindingKey()
    {
        _bindingKeyError = string.IsNullOrWhiteSpace(_form.Key);
        return !_bindingKeyError;
    }

    private string? TokenOrNull()
    {
        return _form.Channel == BotChannelType.Telegram && !string.IsNullOrWhiteSpace(_form.BotToken)
            ? _form.BotToken.Trim()
            : null;
    }

    private async Task ReloadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var list = await Bindings.GetListByBotAsync(BotId);
            _bindings.Clear();
            _bindings.AddRange(list.Items);
        }, "bindings");
    }
}
