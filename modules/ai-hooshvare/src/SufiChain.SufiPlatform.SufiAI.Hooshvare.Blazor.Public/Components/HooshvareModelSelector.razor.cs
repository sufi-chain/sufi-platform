using System.Linq;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareModelSelector : AIHooshvarePublicComponentBase
{
    [Parameter] public Guid HooshvareId { get; set; }

    [Parameter] public Guid WorkspaceId { get; set; }

    [Parameter] public bool AllowUserModelSelection { get; set; }

    [Parameter] public Guid? SessionId { get; set; }

    [Parameter] public Guid? ModelConfigurationId { get; set; }

    [Parameter] public EventCallback<Guid?> ModelConfigurationIdChanged { get; set; }

    [Parameter] public bool Disabled { get; set; }

    [Parameter] public bool ShowCatalogHints { get; set; }

    [Parameter] public bool Compact { get; set; }

    [Parameter] public string? ReasoningEffort { get; set; }

    [Parameter] public EventCallback<string?> ReasoningEffortChanged { get; set; }

    [Parameter] public EventCallback<AIModelRouteDto?> RouteChanged { get; set; }

    [Inject] private BrowserSessionStorageService SessionStorage { get; set; } = default!;

    [Inject] private IAIModelCatalogAppService CatalogAppService { get; set; } = default!;

    private List<AIModelRouteDto> _routes = new();
    private Guid _loadedHooshvareId;
    private Guid _loadedWorkspaceId;
    private Guid? _loadedTenantId;
    private Guid? _loadedSessionId;
    private bool _loadedAllowUserModelSelection;
    private bool _catalogLoaded;
    private bool _compactOpen;
    private bool _effortOpen;
    private bool _publishedRoute;
    private Guid _publishedRouteId;

    protected bool ShouldRenderPicker =>
        HooshvareModelSelection.ShouldRenderPicker(
            AllowUserModelSelection,
            WorkspaceId,
            _routes.Count(route => route.IsUserSelectable));

    protected bool ShowSelectedModel =>
        WorkspaceId != Guid.Empty &&
        _catalogLoaded &&
        SelectedRoute != null;

    protected bool CanChoose => ShouldRenderPicker && !Disabled;

    protected Guid SelectedRouteId =>
        ModelConfigurationId ?? _routes.FirstOrDefault(route => route.IsDefault)?.Id ?? Guid.Empty;

    private AIModelRouteDto? SelectedRoute =>
        _routes.FirstOrDefault(route => route.Id == SelectedRouteId)
        ?? (ModelConfigurationId == null
            ? _routes.FirstOrDefault(route => route.IsReady && route.IsDefault)
              ?? _routes.FirstOrDefault(route => route.IsReady)
              ?? (_routes.Count == 1 ? _routes[0] : null)
            : null);

    private HooshvareModelFamily SelectedFamily =>
        ResolveFamily(SelectedRoute);

    private string SelectedFamilyLabel =>
        SelectedFamily == HooshvareModelFamily.Other
            ? L["Hooshvare:Model"]
            : HooshvareModelFamilyMap.DisplayName(SelectedFamily);

    private string CompactTriggerLabel
    {
        get
        {
            var selected = SelectedRoute;
            if (selected == null)
            {
                return L["Hooshvare:ModelSelector"];
            }

            return FormatRouteName(selected);
        }
    }

    private string CompactTriggerTitle =>
        $"{L["Hooshvare:ModelSelector"]}: {CompactTriggerLabel} · {SelectedFamilyLabel}";

    private string CompactTriggerCssClass =>
        _compactOpen
            ? "hooshvare-model-selector__trigger hooshvare-model-selector__trigger--open"
            : "hooshvare-model-selector__trigger";

    protected override async Task OnParametersSetAsync()
    {
        if (WorkspaceId == Guid.Empty)
        {
            _routes = new List<AIModelRouteDto>();
            _catalogLoaded = false;
            _compactOpen = false;
            _effortOpen = false;
            await PublishSelectedRouteAsync();
            return;
        }

        var tenantId = CurrentTenant.Id;
        var identityChanged =
            !_catalogLoaded ||
            _loadedHooshvareId != HooshvareId ||
            _loadedWorkspaceId != WorkspaceId ||
            _loadedTenantId != tenantId ||
            _loadedSessionId != SessionId ||
            _loadedAllowUserModelSelection != AllowUserModelSelection;

        if (!identityChanged)
        {
            await PublishSelectedRouteAsync();
            return;
        }

        _loadedHooshvareId = HooshvareId;
        _loadedWorkspaceId = WorkspaceId;
        _loadedTenantId = tenantId;
        _loadedSessionId = SessionId;
        _loadedAllowUserModelSelection = AllowUserModelSelection;
        await LoadCatalogAndSelectionAsync();
    }

    private async Task LoadCatalogAndSelectionAsync()
    {
        _publishedRoute = false;
        try
        {
            _routes = await CatalogAppService.GetSelectableRoutesAsync(new GetSelectableModelRoutesInput
            {
                WorkspaceId = WorkspaceId,
                CapabilityType = AICapabilityType.ChatCompletion,
                HooshvareId = HooshvareId == Guid.Empty ? null : HooshvareId
            });
        }
        catch
        {
            _routes = new List<AIModelRouteDto>();
            _catalogLoaded = true;
            await PublishSelectedRouteAsync();
            return;
        }

        _catalogLoaded = true;
        if (!AllowUserModelSelection || _routes.Count <= 1)
        {
            // #340: with selection off the server only accepts the Hooshvare's default route, so publish null.
            var implicitId = HooshvareModelSelection.ImplicitModelConfigurationId(
                AllowUserModelSelection,
                SelectedRoute?.Id,
                SelectedRoute?.IsUserSelectable == true);
            if (implicitId != ModelConfigurationId)
            {
                await ModelConfigurationIdChanged.InvokeAsync(implicitId);
            }

            await PublishSelectedRouteAsync();
            return;
        }

        var stored = await SessionStorage.GetAsync<Guid?>(BuildStorageKey());
        var selected = stored is Guid storedId && _routes.Any(route => route.Id == storedId && route.IsUserSelectable)
            ? storedId
            : _routes.FirstOrDefault(route => route.IsReady && route.IsDefault)?.Id
              ?? _routes.FirstOrDefault(route => route.IsReady)?.Id;
        var selectableId = SelectableRouteId(selected);

        if (selectableId != ModelConfigurationId)
        {
            await ModelConfigurationIdChanged.InvokeAsync(selectableId);
        }

        await PublishRouteAsync(selected);
    }

    private Guid? SelectableRouteId(Guid? routeId)
    {
        if (routeId is not Guid id)
        {
            return null;
        }

        var route = _routes.FirstOrDefault(item => item.Id == id);
        return route is { IsUserSelectable: true } ? id : null;
    }

    private Task PublishSelectedRouteAsync() => PublishRouteAsync(SelectedRoute?.Id);

    private async Task PublishRouteAsync(Guid? routeId)
    {
        var route = routeId is Guid selectedId
            ? _routes.FirstOrDefault(item => item.Id == selectedId) ?? SelectedRoute
            : SelectedRoute;
        var publishedId = route?.Id ?? Guid.Empty;
        if (_publishedRoute && _publishedRouteId == publishedId)
        {
            return;
        }

        _publishedRoute = true;
        _publishedRouteId = publishedId;
        if (RouteChanged.HasDelegate)
        {
            await RouteChanged.InvokeAsync(route);
        }
    }

    private Task ToggleCompactAsync()
    {
        if (Disabled || !CanChoose)
        {
            return Task.CompletedTask;
        }

        _compactOpen = !_compactOpen;
        if (_compactOpen)
        {
            _effortOpen = false;
        }

        return Task.CompletedTask;
    }

    private Task ToggleEffortAsync()
    {
        if (Disabled || EffortOptions.Count == 0)
        {
            return Task.CompletedTask;
        }

        _effortOpen = !_effortOpen;
        if (_effortOpen)
        {
            _compactOpen = false;
        }

        return Task.CompletedTask;
    }

    private async Task OnCompactEffortChosenAsync(string effort)
    {
        _effortOpen = false;
        await OnEffortChangedAsync(effort);
    }

    private async Task OnCompactRouteChosenAsync(Guid routeId)
    {
        _compactOpen = false;
        await OnSelectedRouteChangedAsync(routeId);
    }

    private async Task OnSelectedRouteChangedAsync(Guid routeId)
    {
        var selected = routeId == Guid.Empty ? (Guid?)null : routeId;
        await SessionStorage.SetAsync(BuildStorageKey(), selected);
        await ModelConfigurationIdChanged.InvokeAsync(selected);
        await PublishRouteAsync(selected);
    }

    private string BuildStorageKey()
    {
        var tenantKey = CurrentTenant.Id?.ToString("N") ?? "host";
        var sessionKey = SessionId?.ToString("N") ?? "none";
        return $"hooshvare.model-selection:{tenantKey}:{HooshvareId:N}:{sessionKey}";
    }

    private string GetCompactOptionCssClass(AIModelRouteDto route)
    {
        return route.Id == SelectedRouteId
            ? "hooshvare-model-selector__option hooshvare-model-selector__option--selected"
            : "hooshvare-model-selector__option";
    }

    private static HooshvareModelFamily ResolveFamily(AIModelRouteDto? route) =>
        HooshvareModelFamilyMap.Resolve(route?.ModelId, route?.DisplayName);

    private static string FormatRouteName(AIModelRouteDto route) =>
        string.IsNullOrWhiteSpace(route.DisplayName) ? route.ModelId : route.DisplayName;

    private string FormatRouteMeta(AIModelRouteDto route, HooshvareModelFamily family)
    {
        var parts = new List<string> { HooshvareModelFamilyMap.DisplayName(family) };
        if (route.AcceptsImageInput == true)
        {
            parts.Add(L["AcceptsImageInput"]);
        }

        if (route.AcceptsFileInput == true)
        {
            parts.Add(L["AcceptsFileInput"]);
        }

        if (route.SupportsReasoning == true)
        {
            parts.Add(L["SupportsReasoning"]);
        }

        if (route.IsDefault)
        {
            parts.Add(L["Hooshvare:ModelDefault"]);
        }

        if (!route.IsReady && !string.IsNullOrWhiteSpace(route.UnavailableReason))
        {
            parts.Add(route.UnavailableReason);
        }

        return string.Join(" · ", parts);
    }

    private string SelectedEffort =>
        ReasoningEffort ?? SelectedRoute?.DefaultReasoningEffort ?? EffortOptions.FirstOrDefault() ?? string.Empty;

    private string EffortTriggerTitle =>
        $"{L["ReasoningEffort"]}: {FormatEffort(SelectedEffort)}";

    private string EffortTriggerCssClass =>
        _effortOpen
            ? "hooshvare-model-selector__trigger hooshvare-model-selector__trigger--open"
            : "hooshvare-model-selector__trigger";

    private bool IsSelectedEffort(string effort) =>
        string.Equals(effort, SelectedEffort, StringComparison.OrdinalIgnoreCase);

    private string GetEffortOptionCssClass(string effort) =>
        IsSelectedEffort(effort)
            ? "hooshvare-model-selector__option hooshvare-model-selector__option--selected"
            : "hooshvare-model-selector__option";

    private string FormatEffort(string effort)
    {
        if (string.IsNullOrWhiteSpace(effort))
        {
            return string.Empty;
        }

        var value = effort.Trim();
        var key = value.ToLowerInvariant() switch
        {
            "low" => "ReasoningEffort:Low",
            "medium" => "ReasoningEffort:Medium",
            "high" => "ReasoningEffort:High",
            "xhigh" => "ReasoningEffort:XHigh",
            _ => null
        };
        return key == null ? value : L[key].Value;
    }

    private IReadOnlyList<string> EffortOptions =>
        (SelectedRoute?.SupportsReasoning == true ? SelectedRoute.ReasoningEfforts : null)?
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        ?? Array.Empty<string>();

    private Task OnEffortChangedAsync(string? value)
    {
        return ReasoningEffortChanged.InvokeAsync(value);
    }

    private string FormatRouteLabel(AIModelRouteDto route)
    {
        var label = FormatRouteName(route);
        if (route.IsDefault)
        {
            label = $"{label} ({L["Hooshvare:ModelDefault"]})";
        }

        if (!route.IsReady && !string.IsNullOrWhiteSpace(route.UnavailableReason))
        {
            label = $"{label} — {route.UnavailableReason}";
        }

        return label;
    }
}
