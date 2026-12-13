using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.UI.Layout;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;

[Authorize(SufiComPermissions.Admin.Channels.Default)]
public partial class Channels : SufiComComponentBase
{
    [Inject] protected IChannelAppService ChannelAppService { get; set; } = default!;
    [Inject] protected ITelegramBotConnectionAppService TelegramBotConnections { get; set; } = default!;
    [Inject] protected IFeatureChecker FeatureChecker { get; set; } = default!;
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private List<ChannelDto> _channels = new();
    private ChannelFormOptionsDto _options = new();
    private CreateChannelInput _input = new();
    private string _newQueueName = string.Empty;
    private Guid? _editingId;
    private ChannelDto? _pendingDelete;
    private bool _showEditor;
    private bool _showDelete;
    private bool _busy;
    private bool _canCreate;
    private bool _canEdit;
    private bool _canDelete;
    private bool _telegramChannelEnabled;
    private bool _botEnabled;
    private string _botDisplayName = string.Empty;
    private string _botToken = string.Empty;
    private ChannelConnectorType _bindType = ChannelConnectorType.TelegramBot;
    private Guid? _bindAccountId;
    private List<TelegramBotConnectionDto> _botConnections = new();
    private bool _loaded;
    private bool _loadFailed;

    private string EditorTitle => _editingId.HasValue ? L["Channels:Edit"] : L["Channels:Create"];

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        PageLayout.Title = L["Channels:Title"];
        await EnsureLoadedAsync();
    }

    /// <summary>
    /// CHN-01: load in OnInitializedAsync so prerender/interactive does not leave an empty list
    /// when OnAfterRenderAsync(firstRender) never fires again.
    /// A circuit replace can close the feature cache mid-check. That failure stays unloaded
    /// so the next circuit can try again, and a cancelled check is not treated as "feature off".
    /// </summary>
    private async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        try
        {
            _canCreate = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Channels.Create);
            _canEdit = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Channels.Edit);
            _canDelete = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Channels.Delete);
            _telegramChannelEnabled = await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.Enable)
                && await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.TelegramChannel);
            _loadFailed = false;
            _loaded = true;
            await LoadAsync();
        }
        catch (OperationCanceledException)
        {
            _loaded = false;
            _loadFailed = false;
        }
        catch (Exception ex)
        {
            _loaded = false;
            _loadFailed = true;
            _canCreate = false;
            _canEdit = false;
            _canDelete = false;
            _telegramChannelEnabled = false;
            Logger.LogWarning(
                "Channels page could not read grants or features ({ExceptionType}).",
                ex.GetType().Name);
        }
    }

    protected Task RetryLoadAsync()
    {
        _loaded = false;
        _loadFailed = false;
        return EnsureLoadedAsync();
    }

    protected async Task LoadAsync()
    {
        _busy = true;
        try
        {
            _channels = await ChannelAppService.GetListAsync();
            _options = await ChannelAppService.GetFormOptionsAsync();
            _botConnections = _telegramChannelEnabled
                ? await TelegramBotConnections.GetListAsync()
                : new List<TelegramBotConnectionDto>();
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
        finally
        {
            _busy = false;
        }
    }

    protected async Task OpenCreateAsync()
    {
        if (!_canCreate)
        {
            return;
        }

        _editingId = null;
        _input = new CreateChannelInput();
        _newQueueName = string.Empty;
        _options = await ChannelAppService.GetFormOptionsAsync();
        _showEditor = true;
    }

    protected async Task OpenEditAsync(ChannelDto channel)
    {
        if (!_canEdit)
        {
            return;
        }

        _editingId = channel.Id;
        _input = new CreateChannelInput
        {
            Name = channel.Name,
            DisplayName = channel.DisplayName ?? string.Empty,
            Signature = channel.Signature ?? string.Empty,
            OwningTeamId = channel.OwningTeamId,
            DefaultQueueId = channel.DefaultQueueId,
            BotId = channel.BotId,
            IsEnabled = channel.IsEnabled
        };
        _newQueueName = string.Empty;
        _bindAccountId = null;
        _options = await ChannelAppService.GetFormOptionsAsync();
        _showEditor = true;
    }

    protected void CloseEditor()
    {
        _showEditor = false;
    }

    protected void OnTeamChanged(Guid? value) => _input.OwningTeamId = value;

    protected void OnQueueChanged(Guid? value) => _input.DefaultQueueId = value;

    protected void OnBotChanged(Guid? value) => _input.BotId = value;

    protected void OnEnabledChanged(bool value) => _input.IsEnabled = value;

    protected void OnBotEnabledChanged(bool value) => _botEnabled = value;

    protected void OnBindTypeChanged(ChannelConnectorType value)
    {
        _bindType = value;
        _bindAccountId = null;
    }

    protected void OnBindAccountChanged(Guid? value) => _bindAccountId = value;

    protected List<ChannelOptionDto> AccountsFor(ChannelConnectorType connectorType)
    {
        return connectorType switch
        {
            ChannelConnectorType.TelegramUser => _options.TelegramUsers,
            ChannelConnectorType.TelegramBot => _options.TelegramBots,
            ChannelConnectorType.LiveChatInbox => _options.LiveChatInboxes,
            _ => new List<ChannelOptionDto>()
        };
    }

    protected List<ChannelConnectorDto> ConnectorsFor(Guid channelId)
    {
        return _channels.FirstOrDefault(channel => channel.Id == channelId)?.Connectors ?? new List<ChannelConnectorDto>();
    }

    protected string ConnectorTypeLabel(ChannelConnectorType connectorType)
    {
        return connectorType switch
        {
            ChannelConnectorType.TelegramUser => L["Channels:TelegramUser"],
            ChannelConnectorType.TelegramBot => L["Channels:TelegramBot"],
            ChannelConnectorType.LiveChatInbox => L["Channels:LiveChatInbox"],
            ChannelConnectorType.EmailMailbox => L["Channels:EmailMailbox"],
            _ => connectorType.ToString()
        };
    }

    protected string AccountLabel(ChannelConnectorDto connector)
    {
        if (!Guid.TryParse(connector.ExternalAccountKey, out var id))
        {
            return connector.ExternalAccountKey;
        }

        var name = AccountsFor(connector.ConnectorType).FirstOrDefault(account => account.Id == id)?.Name;
        return string.IsNullOrWhiteSpace(name) ? connector.ExternalAccountKey : name;
    }

    protected async Task ConnectBotAsync()
    {
        if (!_telegramChannelEnabled || string.IsNullOrWhiteSpace(_botDisplayName) || string.IsNullOrWhiteSpace(_botToken))
        {
            return;
        }

        _busy = true;
        try
        {
            await TelegramBotConnections.CreateAsync(new CreateTelegramBotConnectionInput
            {
                DisplayName = _botDisplayName,
                BotToken = _botToken,
                IsEnabled = _botEnabled
            });
            _botToken = string.Empty;
            _botDisplayName = string.Empty;
            _botEnabled = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
        finally
        {
            _busy = false;
        }
    }

    protected async Task BindAsync(Guid channelId)
    {
        if (_bindAccountId is not Guid accountId || accountId == Guid.Empty)
        {
            return;
        }

        _busy = true;
        try
        {
            await ChannelAppService.BindAccountAsync(channelId, new BindChannelAccountInput
            {
                ConnectorType = _bindType,
                ExternalAccountKey = accountId.ToString("D")
            });
            _bindAccountId = null;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
        finally
        {
            _busy = false;
        }
    }

    protected async Task UnbindAsync(Guid channelId, Guid connectorId)
    {
        _busy = true;
        try
        {
            await ChannelAppService.UnbindAccountAsync(channelId, connectorId);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
        finally
        {
            _busy = false;
        }
    }

    protected async Task AddQueueAsync()
    {
        if (string.IsNullOrWhiteSpace(_newQueueName))
        {
            return;
        }

        _busy = true;
        try
        {
            var queue = await ChannelAppService.CreateQueueAsync(new CreateOperatorQueueInput { Name = _newQueueName });
            _options = await ChannelAppService.GetFormOptionsAsync();
            _input.DefaultQueueId = queue.Id;
            _newQueueName = string.Empty;
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
        finally
        {
            _busy = false;
        }
    }

    protected async Task DeleteSelectedQueueAsync()
    {
        if (_input.DefaultQueueId is not Guid queueId || queueId == Guid.Empty)
        {
            return;
        }

        _busy = true;
        try
        {
            await ChannelAppService.DeleteQueueAsync(queueId);
            _input.DefaultQueueId = null;
            _options = await ChannelAppService.GetFormOptionsAsync();
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
        finally
        {
            _busy = false;
        }
    }

    protected async Task SaveAsync()
    {
        _busy = true;
        try
        {
            if (_editingId is Guid id)
            {
                await ChannelAppService.UpdateAsync(id, new UpdateChannelInput
                {
                    Name = _input.Name,
                    DisplayName = _input.DisplayName,
                    Signature = _input.Signature,
                    OwningTeamId = _input.OwningTeamId,
                    DefaultQueueId = _input.DefaultQueueId,
                    BotId = _input.BotId,
                    IsEnabled = _input.IsEnabled
                });
            }
            else
            {
                await ChannelAppService.CreateAsync(_input);
            }

            _showEditor = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
        finally
        {
            _busy = false;
        }
    }

    protected async Task SetEnabledAsync(ChannelDto channel, bool isEnabled)
    {
        if (!_canEdit || channel.IsEnabled == isEnabled)
        {
            return;
        }

        try
        {
            await ChannelAppService.SetEnabledAsync(channel.Id, isEnabled);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
    }

    protected void ConfirmDelete(ChannelDto channel)
    {
        _pendingDelete = channel;
        _showDelete = true;
    }

    protected void CloseDelete()
    {
        _showDelete = false;
        _pendingDelete = null;
    }

    protected async Task DeleteAsync()
    {
        if (_pendingDelete == null)
        {
            return;
        }

        _busy = true;
        try
        {
            await ChannelAppService.DeleteAsync(_pendingDelete.Id);
            CloseDelete();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
        finally
        {
            _busy = false;
        }
    }
}
