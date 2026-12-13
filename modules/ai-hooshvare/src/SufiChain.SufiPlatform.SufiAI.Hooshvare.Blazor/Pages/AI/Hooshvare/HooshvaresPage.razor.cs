using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Pages.AI.Hooshvare;

public partial class HooshvaresPage : AIHooshvareComponentBase
{
    [Inject]
    protected IPageLayout PageLayout { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    private IReadOnlyList<HooshvareDefinitionListDto> _items = Array.Empty<HooshvareDefinitionListDto>();
    private IReadOnlyList<HooshvareDefinitionListDto> _pinnedItems = Array.Empty<HooshvareDefinitionListDto>();
    private IReadOnlyList<SbFilterOption> _sourceModuleFilterItems = Array.Empty<SbFilterOption>();
    private IReadOnlyList<SbFilterOption> _workspaceFilterItems = Array.Empty<SbFilterOption>();
    private IReadOnlyList<WorkspaceDto> _workspaces = Array.Empty<WorkspaceDto>();
    private bool _loading = true;
    private bool _loadFailed;
    private bool _initialLoadStarted;
    private bool _reassignDialogOpen;
    private bool _reassigning;
    private Guid _reassignSourceWorkspaceId;
    private Guid _reassignTargetWorkspaceId;
    private IHooshvareDefinitionAppService? _definitionAppService;
    private HooshvareBusinessLocalizationService? _businessLocalization;
    private readonly HashSet<Guid> _pinnedHooshvareIds = [];
    private readonly HashSet<Guid> _pinBusyIds = [];

    protected IHooshvareDefinitionAppService DefinitionAppService =>
        LazyGetRequiredService(ref _definitionAppService);

    protected HooshvareBusinessLocalizationService BusinessLocalization =>
        LazyGetRequiredService(ref _businessLocalization);

    protected override Task OnInitializedAsync()
    {
        PageLayout.Title = L["Menu:AIHooshvare"];
        PageLayout.Subtitle = L["Hooshvare:Etymology"];
        return Task.CompletedTask;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!firstRender || _initialLoadStarted || IsDisposed)
        {
            return;
        }

        _initialLoadStarted = true;
        await LoadAsync();
    }

    protected virtual string ResolveGridDisplayName(HooshvareDefinitionListDto item)
    {
        if (IsDisposed)
        {
            return item.DisplayName;
        }

        return BusinessLocalization.ResolveText(item.LocalizationResourceName, item.DisplayName);
    }

    protected virtual string ResolveKind(HooshvareKind kind)
    {
        var key = $"Enum:HooshvareKind:{kind}";
        var localized = L[key];
        return string.Equals(localized, key, StringComparison.Ordinal) ? kind.ToString() : localized;
    }

    protected string WorkspaceCellName(HooshvareDefinitionListDto item)
    {
        var workspace = FindWorkspace(item.WorkspaceId);
        return SufiChain.SufiPlatform.SufiAI.Hooshvare.HooshvareWorkspaceCell.DisplayName(workspace?.Name ?? item.WorkspaceName);
    }

    protected string? WorkspaceCellProvider(HooshvareDefinitionListDto item)
    {
        var workspace = FindWorkspace(item.WorkspaceId);
        return SufiChain.SufiPlatform.SufiAI.Hooshvare.HooshvareWorkspaceCell.ProviderModel(
            item.WorkspaceName,
            workspace == null ? null : workspace.Provider.ToString(),
            workspace?.Model);
    }

    private WorkspaceDto? FindWorkspace(Guid workspaceId) =>
        _workspaces.FirstOrDefault(item => item.Id == workspaceId);

    protected virtual string ResolveSourceModule(string sourceModule)
    {
        if (string.IsNullOrWhiteSpace(sourceModule))
        {
            return string.Empty;
        }

        var key = $"Hooshvare:SourceModule:{sourceModule}";
        var localized = L[key];
        return string.Equals(localized, key, StringComparison.Ordinal) ? sourceModule : localized;
    }

    protected bool IsPinned(HooshvareDefinitionListDto item) => _pinnedHooshvareIds.Contains(item.Id);

    // Agent and Copilot kinds are temporarily unavailable; their playground is disabled everywhere.
    protected static bool IsPlaygroundDisabled(HooshvareKind kind) =>
        kind is HooshvareKind.Agent or HooshvareKind.Copilot;

    private void RebuildPinnedItems()
    {
        _pinnedItems = _items.Where(IsPinned).ToList();
    }

    private void RebuildFilterItems()
    {
        _sourceModuleFilterItems = _items
            .Select(item => item.SourceModule)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .Select(value => new SbFilterOption(value, ResolveSourceModule(value)))
            .ToList();
        _workspaceFilterItems = _items
            .Select(item => item.WorkspaceName)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .Select(value => new SbFilterOption(value!, value!))
            .ToList();
    }

    protected async Task TogglePinAsync(Guid id)
    {
        if (IsDisposed || !_pinBusyIds.Add(id))
        {
            return;
        }

        var shouldPin = !_pinnedHooshvareIds.Contains(id);
        if (shouldPin)
        {
            _pinnedHooshvareIds.Add(id);
        }
        else
        {
            _pinnedHooshvareIds.Remove(id);
        }

        RebuildPinnedItems();

        try
        {
            await DefinitionAppService.SetPinnedAsync(id, new SetHooshvarePinnedInput
            {
                Pinned = shouldPin
            });
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            if (shouldPin)
            {
                _pinnedHooshvareIds.Remove(id);
            }
            else
            {
                _pinnedHooshvareIds.Add(id);
            }

            await HandleErrorAsync(exception);
        }
        finally
        {
            _pinBusyIds.Remove(id);
            RebuildPinnedItems();
        }
    }

    protected string GetPlaygroundUrl(Guid id) => $"/panel/admin/ai/hooshvare/{id}/playground";

    protected virtual void OpenPlayground(Guid id)
    {
        Navigation.NavigateTo(GetPlaygroundUrl(id));
    }

    protected virtual void OpenCreate()
    {
        Navigation.NavigateTo(HooshvareEditorPage.NewRoute);
    }

    protected virtual void OpenEdit(Guid id)
    {
        Navigation.NavigateTo(HooshvareEditorPage.EditRoute(id));
    }

    protected int UnboundWorkspaceCount =>
        _items.Count(item => !item.IsWorkspaceAvailable);

    protected virtual async Task LoadAsync()
    {
        if (IsDisposed)
        {
            return;
        }

        // Paint the definition rows as soon as GetList returns. Workspace lookup and
        // pins are secondary: a slow or failing lookup must not keep skeletons up.
        // Do not wrap this call in ExecuteWithLoadingAsync: that helper swallows
        // exceptions after HandleErrorAsync, which would hide the load-failed state.
        _loading = true;
        _loadFailed = false;
        try
        {
            var result = await DefinitionAppService.GetListAsync(new GetHooshvareDefinitionsInput
            {
                MaxResultCount = 1000
            });
            if (IsDisposed)
            {
                return;
            }

            _items = result.Items;
            RebuildFilterItems();
            RebuildPinnedItems();
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            if (IsDisposed)
            {
                return;
            }

            _items = Array.Empty<HooshvareDefinitionListDto>();
            _pinnedItems = Array.Empty<HooshvareDefinitionListDto>();
            _loadFailed = true;
            RebuildFilterItems();
            await HandleErrorAsync(exception);
        }
        finally
        {
            _loading = false;
        }

        if (IsDisposed)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var workspaceResult = await WorkspaceAppService.GetLookupAsync();
            if (IsDisposed)
            {
                return;
            }

            _workspaces = workspaceResult.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }, operationKey: "workspaces", loadingBehavior: LoadingBehavior.None);

        if (IsDisposed)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var pinnedIds = await DefinitionAppService.GetMyPinnedIdsAsync();
            if (IsDisposed)
            {
                return;
            }

            _pinnedHooshvareIds.Clear();
            _pinnedHooshvareIds.UnionWith(pinnedIds);
            RebuildPinnedItems();
        }, operationKey: "pins", loadingBehavior: LoadingBehavior.None);
    }

    protected virtual async Task DeleteAsync(HooshvareDefinitionListDto item)
    {
        var confirmed = await Message.ConfirmAsync(L["Hooshvare:DeleteConfirm", ResolveGridDisplayName(item)]);
        if (!confirmed)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await DefinitionAppService.DeleteAsync(item.Id);
            if (!IsDisposed)
            {
                await LoadAsync();
            }
        }, operationKey: "delete", loadingBehavior: LoadingBehavior.None);
    }

    private IReadOnlyList<WorkspaceDto> _activeWorkspaces =>
        _workspaces.Where(item => item.IsActive).ToList();

    private string FormatWorkspaceLabel(WorkspaceDto workspace)
    {
        var label = $"{workspace.Name} ({workspace.Provider} / {workspace.Model})";
        return workspace.IsInherited ? $"{label} · {L["Hooshvare:InheritedWorkspace"]}" : label;
    }

    protected IReadOnlyList<ReassignSourceOption> ReassignSourceOptions
    {
        get
        {
            return _items
                .GroupBy(item => item.WorkspaceId)
                .Select(group =>
                {
                    var sample = group.First();
                    var label = sample.IsWorkspaceAvailable && !string.IsNullOrWhiteSpace(sample.WorkspaceName)
                        ? sample.WorkspaceName
                        : $"{L["Hooshvare:WorkspaceUnavailable"]} ({sample.WorkspaceId.ToString()[..8]})";
                    return new ReassignSourceOption(sample.WorkspaceId, $"{label} ({group.Count()})");
                })
                .OrderBy(option => option.Label, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }

    protected virtual Task OpenReassignDialogAsync()
    {
        var unboundSource = _items
            .Where(item => !item.IsWorkspaceAvailable)
            .Select(item => item.WorkspaceId)
            .Distinct()
            .Take(2)
            .ToList();
        _reassignSourceWorkspaceId = unboundSource.Count == 1
            ? unboundSource[0]
            : Guid.Empty;
        _reassignTargetWorkspaceId = _activeWorkspaces.FirstOrDefault()?.Id ?? Guid.Empty;
        _reassignDialogOpen = true;
        return Task.CompletedTask;
    }

    protected virtual Task CloseReassignDialogAsync()
    {
        _reassignDialogOpen = false;
        return Task.CompletedTask;
    }

    protected virtual Task OnReassignDialogOpenChangedAsync(bool open)
    {
        _reassignDialogOpen = open;
        return Task.CompletedTask;
    }

    protected virtual Task OnReassignSourceChangedAsync(Guid workspaceId)
    {
        _reassignSourceWorkspaceId = workspaceId;
        return Task.CompletedTask;
    }

    protected virtual Task OnReassignTargetChangedAsync(Guid workspaceId)
    {
        _reassignTargetWorkspaceId = workspaceId;
        return Task.CompletedTask;
    }

    protected virtual async Task ReassignWorkspaceAsync()
    {
        if (_reassignTargetWorkspaceId == Guid.Empty
            || !_activeWorkspaces.Any(workspace => workspace.Id == _reassignTargetWorkspaceId))
        {
            await Message.ErrorAsync(L["Hooshvare:CreateWorkspaceRequired"]);
            return;
        }

        if (_reassignSourceWorkspaceId == _reassignTargetWorkspaceId)
        {
            await Message.ErrorAsync(L["Hooshvare:ChangeWorkspaceSame"]);
            return;
        }

        var target = _activeWorkspaces.First(workspace => workspace.Id == _reassignTargetWorkspaceId);
        var matchCount = _reassignSourceWorkspaceId == Guid.Empty
            ? _items.Count(item => item.WorkspaceId != _reassignTargetWorkspaceId)
            : _items.Count(item => item.WorkspaceId == _reassignSourceWorkspaceId);
        var confirmed = await Message.ConfirmAsync(
            L["Hooshvare:ChangeWorkspaceConfirm", matchCount, target.Name]);
        if (!confirmed)
        {
            return;
        }

        _reassigning = true;
        try
        {
            await ExecuteWithLoadingAsync(async () =>
            {
                var result = await DefinitionAppService.ReassignWorkspaceAsync(new ReassignHooshvareWorkspaceInput
                {
                    SourceWorkspaceId = _reassignSourceWorkspaceId == Guid.Empty
                        ? null
                        : _reassignSourceWorkspaceId,
                    TargetWorkspaceId = _reassignTargetWorkspaceId
                });
                if (IsDisposed)
                {
                    return;
                }

                _reassignDialogOpen = false;
                await LoadAsync();
                if (!IsDisposed)
                {
                    var message = result.UpdatedCount == 0
                        ? L["Hooshvare:ChangeWorkspaceNone"]
                        : L["Hooshvare:ChangeWorkspaceSuccess", result.UpdatedCount];
                    await Message.SuccessAsync(message);
                }
            }, operationKey: "reassign-workspace", loadingBehavior: LoadingBehavior.None);
        }
        finally
        {
            _reassigning = false;
        }
    }

    protected sealed record ReassignSourceOption(Guid Id, string Label);
}
