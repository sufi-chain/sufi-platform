using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiBlazor.Theming;
using SufiChain.SufiBlazor.Components;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;

[Authorize(SufiComPermissions.Admin.TelegramConnections.View)]
public partial class TelegramConnections : SufiComComponentBase
{
    [Inject] protected ITelegramConnectionAppService ConnectionAppService { get; set; } = default!;
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private List<TelegramConnectionDto> _connections = new();
    private bool _showCreate;
    private bool _showWizard;
    private bool _busy;

    private CreateTelegramConnectionInput _createInput = new();
    private TelegramConnectionDto? _wizardConnection;
    private string _code = string.Empty;
    private string _password = string.Empty;

    private bool _canManage;
    private bool _canConnect;
    private bool _canDisconnect;

    protected bool IsBusy => _busy;

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["TelegramConnections:Title"];
        _canManage = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.TelegramConnections.Manage);
        _canConnect = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.TelegramConnections.Connect);
        _canDisconnect = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.TelegramConnections.Disconnect);
        await LoadAsync();
    }

    protected async Task LoadAsync()
    {
        _busy = true;
        try
        {
            _connections = await ConnectionAppService.GetListAsync();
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

    protected async Task OpenCreateDialogAsync()
    {
        if (!_canManage)
        {
            return;
        }

        _createInput = new CreateTelegramConnectionInput();
        _showCreate = true;
    }

    protected void CloseCreateDialog()
    {
        _showCreate = false;
    }

    protected async Task CreateAsync()
    {
        _busy = true;
        try
        {
            await ConnectionAppService.CreateAsync(_createInput);
            _showCreate = false;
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

    protected async Task SetDefaultAsync(TelegramConnectionDto connection, bool isDefault)
    {
        if (!_canManage)
        {
            return;
        }

        await ConnectionAppService.SetDefaultOutboundAsync(connection.Id, new SetTelegramDefaultOutboundInput { IsDefaultOutbound = isDefault });
        await LoadAsync();
    }

    protected async Task ToggleEnabledAsync(TelegramConnectionDto connection, bool enabled)
    {
        if (!_canManage)
        {
            return;
        }

        await ConnectionAppService.SetEnabledAsync(connection.Id, enabled);
        await LoadAsync();
    }

    protected void OpenConnectWizardAsync(TelegramConnectionDto connection)
    {
        if (!_canConnect)
        {
            return;
        }

        _wizardConnection = connection;
        _code = string.Empty;
        _password = string.Empty;
        _showWizard = true;
    }

    protected void CloseWizard()
    {
        _showWizard = false;
        _wizardConnection = null;
    }

    protected async Task PrepareAsync()
    {
        await RunWizardStepAsync(() => ConnectionAppService.PrepareConnectionAsync(_wizardConnection!.Id));
    }

    protected async Task SubmitCodeAsync()
    {
        await RunWizardStepAsync(() => ConnectionAppService.SubmitCodeAsync(_wizardConnection!.Id, new SubmitTelegramCodeInput { Code = _code }));
    }

    protected async Task SubmitPasswordAsync()
    {
        await RunWizardStepAsync(() => ConnectionAppService.SubmitPasswordAsync(_wizardConnection!.Id, new SubmitTelegramPasswordInput { Password = _password }));
    }

    protected async Task DisconnectAsync(TelegramConnectionDto connection)
    {
        if (!_canDisconnect)
        {
            return;
        }

        _busy = true;
        try
        {
            await ConnectionAppService.DisconnectAsync(connection.Id);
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

    protected async Task DeleteAsync(TelegramConnectionDto connection)
    {
        if (!_canManage)
        {
            return;
        }

        if (!await Message.ConfirmAsync(L["TelegramConnections:DeleteConfirm"]))
        {
            return;
        }

        _busy = true;
        try
        {
            await ConnectionAppService.DeleteAsync(connection.Id);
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

    private async Task RunWizardStepAsync(Func<Task<TelegramConnectionDto>> step)
    {
        if (_wizardConnection is null)
        {
            return;
        }

        _busy = true;
        try
        {
            _wizardConnection = await step();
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

    protected SbColor AuthStateColor(TelegramAuthState state) => state switch
    {
        TelegramAuthState.Ready => SbColor.Success,
        TelegramAuthState.Error => SbColor.Danger,
        TelegramAuthState.Disconnected => SbColor.Muted,
        _ => SbColor.Warning
    };

    protected string AuthStateLabel(TelegramAuthState state) => L[$"TelegramAuthState:{state}"];
}
