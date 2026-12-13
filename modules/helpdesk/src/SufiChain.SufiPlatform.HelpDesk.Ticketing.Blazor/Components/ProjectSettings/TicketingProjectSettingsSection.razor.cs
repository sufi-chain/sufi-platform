using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.ProjectSettings;

public partial class TicketingProjectSettingsSection : IDisposable
{
    [Parameter] public Guid ProjectId { get; set; }

    [Inject] protected HelpDeskEmbeddedChrome Chrome { get; set; } = default!;

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;

    private bool _resolved;
    private bool _scrolledToBlock;
    private bool _canRouting;
    private bool _canSla;
    private bool _canNotifications;
    private bool _canWorkflows;
    private bool _canIssueTypes;
    private bool _canBoards;
    private bool _canAutomation;
    private bool _canPresence;
    private string? _open;

    protected override async Task OnParametersSetAsync()
    {
        _canRouting = await AllowAsync(TicketingPermissions.ManageRouting);
        _canSla = await AllowAsync(TicketingPermissions.ManageSla);
        _canNotifications = await AllowAsync(TicketingPermissions.ManageNotifications);
        _canWorkflows = await AllowAsync(TicketingPermissions.ManageWorkflows);
        _canIssueTypes = await AllowAsync(TicketingPermissions.ManageIssueTypes);
        _canBoards = await AllowAsync(TicketingPermissions.ManageBoards);
        _canAutomation = await AllowAsync(TicketingPermissions.ManageAutomation);
        _canPresence = await AllowAsync(TicketingPermissions.ManageAgentPresence);
        _resolved = true;
        _open ??= ReadBlock(NavigationManager.Uri);
        SyncChrome();
    }

    private void Toggle(string key)
    {
        _open = key;
        SyncChrome();
    }

    private void CloseEditor()
    {
        _open = null;
        SyncChrome();
    }

    private void SyncChrome()
    {
        if (string.IsNullOrEmpty(_open))
        {
            Chrome.Clear();
            return;
        }

        Chrome.SetBack(EventCallback.Factory.Create(this, CloseEditor));
    }

    public void Dispose() => Chrome.Clear();

    private EventCallback EmbeddedBack => EventCallback.Factory.Create(this, CloseEditor);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_resolved || _scrolledToBlock)
        {
            return;
        }

        var block = ReadBlock(NavigationManager.Uri);
        if (string.IsNullOrEmpty(block))
        {
            return;
        }

        _scrolledToBlock = true;
        var selector = "#" + block;
        try
        {
            await JsRuntime.InvokeVoidAsync("SufiBlazor.settingsLayout.scrollIntoView", null, selector);
            await JsRuntime.InvokeVoidAsync("SufiBlazor.settingsLayout.focusSelector", null, selector);
        }
        catch (JSException)
        {
        }
    }

    private static string? ReadBlock(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var absolute) || string.IsNullOrEmpty(absolute.Query))
        {
            return null;
        }

        foreach (var pair in absolute.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            var key = Uri.UnescapeDataString(parts[0].Replace("+", " ", StringComparison.Ordinal));
            if (!string.Equals(key, ProjectSettingsSections.BlockQueryParameter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var value = parts.Length == 2
                ? Uri.UnescapeDataString(parts[1].Replace("+", " ", StringComparison.Ordinal))
                : string.Empty;
            return ProjectSettingsSections.BlockId(value);
        }

        return null;
    }

    private async Task<bool> AllowAsync(string permission)
    {
        try
        {
            return await ProjectSettingsSectionVisibility.AllowAsync(permission, IsGrantedAsync);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Ticketing project settings hid {Permission} because the check failed.", permission);
            return false;
        }
    }
}
