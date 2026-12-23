using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Components.Routing;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareGlobalLauncher
{
    private readonly List<GlobalAiAgentChoice> _related = [];
    private GlobalAiAgentChoice? _selected;
    private bool _visible;
    private bool _dockLeft;
    private string _path = "/";
    private bool _loading;

    protected override async Task OnInitializedAsync()
    {
        Navigation.LocationChanged += OnLocationChanged;
        await RefreshAsync();
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs args)
    {
        _ = InvokeAsync(async () =>
        {
            try
            {
                await RefreshAsync();
                await InvokeAsync(StateHasChanged);
            }
            catch (ObjectDisposedException)
            {
            }
        });
    }

    private async Task RefreshAsync()
    {
        var nextPath = GlobalAiLauncherPolicy.Normalize(Navigation.ToBaseRelativePath(Navigation.Uri));
        var pathChanged = !string.Equals(nextPath, _path, StringComparison.OrdinalIgnoreCase);
        _path = nextPath;
        _dockLeft = GlobalAiLauncherPolicy.Dock(System.Globalization.CultureInfo.CurrentUICulture.Name) == GlobalAiDock.Left;
        var user = await CurrentUserAsync();
        var authenticated = user.Identity?.IsAuthenticated == true;
        var allowed = authenticated && await IsGrantedAsync(AIHooshvarePermissions.Use);
        _visible = GlobalAiLauncherPolicy.CanShow(authenticated, allowed, _path, LauncherGate.IsSuppressed);
        if (!_visible)
        {
            _related.Clear();
            _selected = null;
            return;
        }

        if (pathChanged)
        {
            LauncherState.ClearSelection();
            _selected = null;
        }

        await LoadRelatedAsync();
    }

    private async Task<ClaimsPrincipal> CurrentUserAsync()
    {
        var state = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        return state.User;
    }

    private async Task LoadRelatedAsync()
    {
        if (_loading)
        {
            return;
        }

        _loading = true;
        try
        {
            var listed = await Catalog.GetListAsync(new GetHooshvareCatalogInput());
            _related.Clear();
            _related.AddRange(GlobalAiLauncherPolicy.Order(
                listed
                    .Where(item => GlobalAiLauncherPolicy.IsWidgetHooshvare(item.Kind))
                    .Where(item => GlobalAiLauncherPolicy.RelatesToPage(_path, item.SourceModule))
                    .Select(GlobalAiAgentChoice.FromCatalog)));
            ApplySelection();
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Page hooshvares could not be loaded for the global launcher.");
            _related.Clear();
            _selected = null;
        }
        finally
        {
            _loading = false;
        }
    }

    private void ApplySelection()
    {
        if (_related.Count == 1)
        {
            _selected = _related[0];
            LauncherState.Select(_selected.Id);
            return;
        }

        if (LauncherState.SelectedHooshvareId is Guid selectedId)
        {
            _selected = _related.FirstOrDefault(item => item.Id == selectedId);
        }
    }

    private Task Toggle()
    {
        LauncherState.Toggle();
        return InvokeAsync(StateHasChanged);
    }

    private Task Select(Guid hooshvareId)
    {
        LauncherState.Select(hooshvareId);
        _selected = _related.FirstOrDefault(item => item.Id == hooshvareId);
        return Task.CompletedTask;
    }

    private Task Back()
    {
        LauncherState.ClearSelection();
        _selected = null;
        return Task.CompletedTask;
    }

    public void Dispose() => Navigation.LocationChanged -= OnLocationChanged;
}
