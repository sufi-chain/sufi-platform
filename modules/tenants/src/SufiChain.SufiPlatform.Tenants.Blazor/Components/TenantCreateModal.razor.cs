using System.Collections;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiPlatform.Tenants;
using SufiChain.SufiPlatform.Tenants.Localization;
using SufiChain.SufiPlatform.UI.Blazor;

namespace SufiChain.SufiPlatform.Tenants.Blazor.Components;

public partial class TenantCreateModal : TenantsComponentBase
{

    private static class LoadingKeys
    {
        public const string Create = "create";
    }

    private ITenantAppService TenantAppService => LazyGetRequiredService(ref _tenantAppService);
    private ITenantAppService? _tenantAppService;

    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    [Parameter] public EventCallback OnTenantCreated { get; set; }

    private SbForm? _formRef;
    private SbTextField<string>? _nameField;
    private SbTextField<string>? _emailField;
    private SbTextField<string>? _passwordField;
    private TenantCreateDto _model = new();
    private string? _error;
    private bool _open;
    private bool _confirmingClose;

    protected override void OnParametersSet()
    {
        if (Open && !_open)
        {
            _model = new TenantCreateDto();
            _error = null;
        }

        _open = Open;
    }

    private Task Hide()
    {
        return SetOpenAsync(false);
    }

    private async Task OnOpenChangedAsync(bool open)
    {
        if (open)
        {
            await SetOpenAsync(true);
            return;
        }

        if (!await ConfirmDiscardAsync())
        {
            Open = true;
            await InvokeAsync(StateHasChanged);
            return;
        }

        await SetOpenAsync(false);
    }

    private async Task CancelAsync()
    {
        if (await ConfirmDiscardAsync())
        {
            await SetOpenAsync(false);
        }
    }

    private async Task<bool> ConfirmDiscardAsync()
    {
        if (!TenantCreatePrompt.HasDraft(_model.Name, _model.AdminEmailAddress, _model.AdminPassword) || _confirmingClose)
        {
            return true;
        }

        _confirmingClose = true;
        try
        {
            return await Message.ConfirmAsync(L["UnsavedTenantChanges"]);
        }
        finally
        {
            _confirmingClose = false;
        }
    }

    private async Task SetOpenAsync(bool open)
    {
        Open = open;
        await OpenChanged.InvokeAsync(open);
    }

    private async Task OnInvalidSubmitAsync(EditContext _)
    {
        var field = TenantCreateFocus.FirstInvalid(_model);
        var target = field switch
        {
            "AdminEmailAddress" => _emailField,
            "AdminPassword" => _passwordField,
            _ => _nameField
        };
        if (target != null)
        {
            await target.FocusAsync();
        }
    }

    private Task OnValidSubmitAsync() => ExecuteWithLoadingAsync(async () =>
    {
        _error = null;
        var createTask = TenantAppService.CreateAsync(_model);
        var finished = await Task.WhenAny(createTask, PollUntilTenantExistsAsync());
        if (finished != createTask)
        {
            await Notify.SuccessAsync(L["TenantCreatedSuccessfully"]);
            await OnTenantCreated.InvokeAsync();
            await Hide();
            return;
        }

        try
        {
            await createTask;
        }
        catch (Volo.Abp.BusinessException exception) when (!string.IsNullOrEmpty(exception.Code))
        {
            _error = Localize(exception);
            return;
        }
        catch (Exception)
        {
            if (!await TenantAlreadyCreatedAsync())
            {
                throw;
            }
        }

        await Notify.SuccessAsync(L["TenantCreatedSuccessfully"]);
        await OnTenantCreated.InvokeAsync();
        await Hide();
    }, LoadingKeys.Create);

    private async Task PollUntilTenantExistsAsync()
    {
        for (var attempt = 0; attempt < 45; attempt++)
        {
            await Task.Delay(2000);
            if (await TenantAlreadyCreatedAsync())
            {
                return;
            }
        }

        await Task.Delay(Timeout.InfiniteTimeSpan);
    }

    private async Task<bool> TenantAlreadyCreatedAsync()
    {
        if (string.IsNullOrWhiteSpace(_model.Name))
        {
            return false;
        }

        try
        {
            var list = await TenantAppService.GetListAsync(new GetTenantsInput
            {
                Filter = _model.Name,
                MaxResultCount = 20
            });
            return list.Items.Any(item => string.Equals(item.Name, _model.Name, StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return false;
        }
    }

    private string Localize(Volo.Abp.BusinessException exception)
    {
        var text = L[exception.Code!].Value;
        foreach (DictionaryEntry entry in exception.Data)
        {
            text = text.Replace(
                "{" + entry.Key + "}",
                entry.Value?.ToString() ?? string.Empty,
                StringComparison.Ordinal);
        }

        return TenantCreatePrompt.WithErrorCode(text, exception.Code);
    }
}
