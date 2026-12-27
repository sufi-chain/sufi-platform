using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Categories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.Menus.Permissions;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Components.ProjectSettings;

public partial class CategoryNavigationTab
{
    private const int MaxMenuDepth = 5;

    private static class LoadingKeys
    {
        public const string Load = "load";
        public const string Save = "save";
        public const string Move = "move";
        public const string EditLoad = "edit-load";
    }

    [Parameter]
    public Guid ProjectId { get; set; }

    [CascadingParameter]
    public ProjectSettingsSectionActions? SectionActions { get; set; }

    [Inject]
    private IJSRuntime JSRuntime { get; set; } = default!;

    private IMenuAppService MenuAppService => LazyGetRequiredService(ref _menuAppService);
    private IMenuAppService? _menuAppService;

    private IMenuItemAppService MenuItemAppService => LazyGetRequiredService(ref _menuItemAppService);
    private IMenuItemAppService? _menuItemAppService;

    private MenuDto? _menu;
    private List<MenuItemTreeDto> _items = [];
    private List<MenuItemTreeDto> _flatItems = [];
    private CreateMenuItemDto _model = new();
    private string _parentId = string.Empty;
    private string? _lengthError;
    private Guid? _editingItemId;
    private Guid _loadedProjectId;
    private bool _dialogOpen;
    // sufi-chain#418: a new key per dialog open recreates the fields, so text typed in a discarded
    // dialog can't survive inside a field whose bound value didn't change (e.g. null -> null).
    private int _dialogSession;
    private bool _focusPending;
    private bool _canManageMenuItems;
    private ElementReference _dialogFocusHost;
    private string _baselineDisplayName = string.Empty;
    private string _baselineSlug = string.Empty;
    private string? _baselineDescription;
    private string _baselineParentId = string.Empty;
    private MenuItemTreeDto? _draggingItem;
    private HashSet<Guid> _forbiddenDropIds = [];
    private HashSet<Guid> _editingDescendantIds = [];
    private bool IsEditing => _editingItemId.HasValue;

    private string CategorySlugHelper =>
        L["KnowledgeBase:MenuItemSlugHint"] + " " + L["KnowledgeBase:CategorySlugLimit", KnowledgeBaseConsts.MaxCategorySlugLength];

    private bool IsDirty =>
        !string.Equals(_model.DisplayName ?? string.Empty, _baselineDisplayName, StringComparison.Ordinal)
        || !string.Equals(_model.Slug ?? string.Empty, _baselineSlug, StringComparison.Ordinal)
        || !string.Equals(_model.Description ?? string.Empty, _baselineDescription ?? string.Empty, StringComparison.Ordinal)
        || !string.Equals(_parentId, _baselineParentId, StringComparison.Ordinal);

    private IEnumerable<MenuItemTreeDto> ParentOptions =>
        _flatItems.Where(x => !IsEditing || (x.Id != _editingItemId && !_editingDescendantIds.Contains(x.Id)));

    protected override async Task OnInitializedAsync()
    {
        _canManageMenuItems = await IsGrantedAsync(MenusPermissions.Menus.ManageItems);
        if (_canManageMenuItems)
        {
            SectionActions?.RegisterAdd(
                ProjectSettingsSections.Menu,
                L["KnowledgeBase:CreateMenuItem"],
                () => _ = InvokeAsync(async () =>
                {
                    await OpenCreateRootAsync();
                    await InvokeAsync(StateHasChanged);
                }));
        }

        await base.OnInitializedAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (!_focusPending || !_dialogOpen)
        {
            return;
        }

        _focusPending = false;
        try
        {
            await JSRuntime.InvokeVoidAsync(
                "SufiBlazor.settingsLayout.focusSelector",
                _dialogFocusHost,
                "input.sb-text-field__input, .sb-text-field__input");
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SectionActions?.Clear(ProjectSettingsSections.Menu);
        }

        base.Dispose(disposing);
    }

    protected override async Task OnParametersSetAsync()
    {
        if (ProjectId == Guid.Empty || ProjectId == _loadedProjectId)
        {
            return;
        }

        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            _menu = await GetOrCreateMenuAsync();
            _items = await MenuItemAppService.GetTreeAsync(new GetMenuTreeInput { MenuId = _menu.Id });
            _flatItems = Flatten(_items).ToList();
            _loadedProjectId = ProjectId;
            EndDrag();
            ResetForm();
        }, LoadingKeys.Load);
    }

    private async Task<MenuDto> GetOrCreateMenuAsync()
    {
        try
        {
            return await MenuAppService.GetByNameAsync(KnowledgeBaseConsts.CategoryMenuContextType, ProjectId, KnowledgeBaseConsts.CategoryMenuName);
        }
        catch (Volo.Abp.Domain.Entities.EntityNotFoundException)
        {
            return await MenuAppService.CreateAsync(new CreateMenuDto
            {
                ContextType = KnowledgeBaseConsts.CategoryMenuContextType,
                ContextId = ProjectId,
                Name = KnowledgeBaseConsts.CategoryMenuName,
                DisplayName = L["KnowledgeBase:ProjectMenu"],
                Description = L["KnowledgeBase:ProjectMenu"]
            });
        }
    }

    private Task RefreshAsync() => LoadAsync();

    private async Task OpenDialogAsync(Action prepare)
    {
        prepare();
        CaptureBaseline();
        _dialogSession++;
        _dialogOpen = true;
        _focusPending = true;
        await InvokeAsync(StateHasChanged);
    }

    private async Task OpenCreateRootAsync()
    {
        await EnsureMenuLoadedAsync();
        await OpenDialogAsync(ResetForm);
    }

    // The save-bar Add can fire before OnParametersSet finished loading; without a menu Save did nothing (sufi-chain#457).
    private async Task EnsureMenuLoadedAsync()
    {
        if (_menu == null && ProjectId != Guid.Empty)
        {
            await LoadAsync();
        }
    }

    private Task OpenCreateChildAsync(Guid parentId) =>
        OpenDialogAsync(() =>
        {
            ResetForm();
            _parentId = parentId.ToString();
        });

    private async Task EditAsync(MenuItemTreeDto item)
    {
        await OpenDialogAsync(() =>
        {
            _editingItemId = item.Id;
            _editingDescendantIds = CollectDescendantIds(item);
            _parentId = item.ParentId?.ToString() ?? string.Empty;
            _model = new CreateMenuItemDto
            {
                MenuId = item.MenuId,
                ParentId = item.ParentId,
                Name = item.Name,
                DisplayName = ResolveEditableDisplayName(item.DisplayName, null, item.Name),
                DisplayNames = item.DisplayNames,
                Slug = item.Slug,
                Description = item.Description,
                DisplayOrder = item.DisplayOrder,
                Kind = item.Kind,
                DisplayType = item.DisplayType,
                LinkTarget = item.LinkTarget,
                IsActive = item.IsActive,
                IsVisible = item.IsVisible
            };
        });

        // Load GetAsync so DisplayName stays the stored key / DisplayNames map,
        // not the culture-resolved label from GetTreeAsync.
        await ExecuteWithLoadingAsync(async () =>
        {
            var stored = await MenuItemAppService.GetAsync(item.Id);
            if (_editingItemId != stored.Id)
            {
                return;
            }

            _parentId = stored.ParentId?.ToString() ?? string.Empty;
            _model = new CreateMenuItemDto
            {
                MenuId = stored.MenuId,
                ParentId = stored.ParentId,
                Name = stored.Name,
                DisplayName = ResolveEditableDisplayName(stored.DisplayName, item.DisplayName, stored.Name),
                DisplayNames = stored.DisplayNames,
                Slug = stored.Slug,
                Description = stored.Description,
                DisplayOrder = stored.DisplayOrder,
                Kind = stored.Kind,
                DisplayType = stored.DisplayType,
                LinkTarget = stored.LinkTarget,
                IsActive = stored.IsActive,
                IsVisible = stored.IsVisible
            };
            CaptureBaseline();
        }, LoadingKeys.EditLoad);
    }

    private async Task SaveAsync()
    {
        await EnsureMenuLoadedAsync();
        if (_menu == null || string.IsNullOrWhiteSpace(_model.DisplayName))
        {
            await Message.ErrorAsync(L["KnowledgeBase:MenuItemNameRequired"]);
            return;
        }

        if (GetParentDepth(_parentId) >= MaxMenuDepth)
        {
            await Message.ErrorAsync(L["KnowledgeBase:MenuDepthExceeded"]);
            return;
        }

        var slug = string.IsNullOrWhiteSpace(_model.Slug) ? Slugify(_model.DisplayName) : _model.Slug;
        _lengthError = CategoryLengthError(_model.DisplayName, slug);
        if (_lengthError != null)
        {
            await Message.ErrorAsync(_lengthError);
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _model.MenuId = _menu.Id;
            _model.ParentId = Guid.TryParse(_parentId, out var parentId) ? parentId : null;
            _model.Name = string.IsNullOrWhiteSpace(_model.Name) ? KnowledgeBaseConsts.CategoryMenuItemName : _model.Name;
            _model.Slug = slug;
            _model.Kind = MenuItemKind.Container;
            _model.DisplayType = MenuItemDisplayType.Category;
            _model.LinkTarget = MenuLinkTarget.SameTab;
            _model.IsActive = true;
            _model.IsVisible = true;

            if (IsEditing)
            {
                await MenuItemAppService.UpdateAsync(_editingItemId!.Value, new UpdateMenuItemDto
                {
                    ParentId = _model.ParentId,
                    Name = _model.Name,
                    DisplayName = _model.DisplayName,
                    Slug = _model.Slug,
                    Description = _model.Description,
                    DisplayOrder = _model.DisplayOrder,
                    Kind = _model.Kind,
                    DisplayType = _model.DisplayType,
                    LinkTarget = _model.LinkTarget,
                    IsActive = true,
                    IsVisible = true
                });
            }
            else
            {
                _model.DisplayOrder = NextDisplayOrder(_model.ParentId);
                await MenuItemAppService.CreateAsync(_model);
            }

            await Message.SuccessAsync(L["SavedSuccessfully"]);
            _dialogOpen = false;
            _loadedProjectId = Guid.Empty;
            await LoadAsync();
        }, LoadingKeys.Save);
    }

    private Task MoveUpAsync(MenuItemTreeDto item) => ShiftSiblingAsync(item, -1);

    private Task MoveDownAsync(MenuItemTreeDto item) => ShiftSiblingAsync(item, 1);

    private async Task ShiftSiblingAsync(MenuItemTreeDto item, int delta)
    {
        var siblings = SiblingList(item).ToList();
        var index = siblings.FindIndex(x => x.Id == item.Id);
        var target = index + delta;
        if (index < 0 || target < 0 || target >= siblings.Count)
        {
            return;
        }

        (siblings[index], siblings[target]) = (siblings[target], siblings[index]);
        await ExecuteWithLoadingAsync(async () =>
        {
            for (var i = 0; i < siblings.Count; i++)
            {
                if (siblings[i].DisplayOrder == i)
                {
                    continue;
                }

                await MenuItemAppService.ReorderAsync(siblings[i].Id, i);
            }

            _loadedProjectId = Guid.Empty;
            await LoadAsync();
        }, LoadingKeys.Move);
    }

    private IEnumerable<MenuItemTreeDto> SiblingList(MenuItemTreeDto item)
    {
        if (item.ParentId == null)
        {
            return _items;
        }

        return _flatItems.FirstOrDefault(x => x.Id == item.ParentId)?.Children ?? [];
    }

    private Task BeginDrag(MenuItemTreeDto item)
    {
        _draggingItem = item;
        _forbiddenDropIds = CollectDescendantIds(item);
        _forbiddenDropIds.Add(item.Id);
        return Task.CompletedTask;
    }

    private void EndDrag()
    {
        _draggingItem = null;
        _forbiddenDropIds = [];
    }

    private async Task DropOnRootAsync()
    {
        if (_draggingItem == null)
        {
            return;
        }

        await MoveDraggedAsync(null, NextDisplayOrder(null));
    }

    private async Task DropOnItemAsync(MenuDropRequest drop)
    {
        if (_draggingItem == null || _forbiddenDropIds.Contains(drop.Target.Id))
        {
            return;
        }

        Guid? parentId;
        int displayOrder;
        switch (drop.Position)
        {
            case MenuDropPosition.Into:
                if (GetParentDepth(drop.Target.Id.ToString()) >= MaxMenuDepth)
                {
                    await Message.ErrorAsync(L["KnowledgeBase:MenuDepthExceeded"]);
                    EndDrag();
                    return;
                }

                parentId = drop.Target.Id;
                displayOrder = NextDisplayOrder(drop.Target.Id);
                break;
            case MenuDropPosition.Before:
                parentId = drop.Target.ParentId;
                displayOrder = drop.Target.DisplayOrder;
                break;
            default:
                parentId = drop.Target.ParentId;
                displayOrder = drop.Target.DisplayOrder + 1;
                break;
        }

        await MoveDraggedAsync(parentId, displayOrder);
    }

    private async Task MoveDraggedAsync(Guid? parentId, int displayOrder)
    {
        if (_draggingItem == null)
        {
            return;
        }

        var id = _draggingItem.Id;
        EndDrag();

        await ExecuteWithLoadingAsync(async () =>
        {
            await MenuItemAppService.MoveAsync(id, new MoveMenuItemDto
            {
                ParentId = parentId,
                DisplayOrder = displayOrder
            });
            _loadedProjectId = Guid.Empty;
            await LoadAsync();
        }, LoadingKeys.Move);
    }

    private async Task DeleteAsync(Guid id)
    {
        if (!await Message.ConfirmAsync(L["AreYouSure"]))
        {
            return;
        }

        await MenuItemAppService.DeleteAsync(id);
        _loadedProjectId = Guid.Empty;
        await LoadAsync();
    }

    private async Task ResetFormAsync()
    {
        if (!await ConfirmDiscardIfDirtyAsync())
        {
            return;
        }

        ResetForm();
        _dialogOpen = false;
    }

    private async Task OnDialogOpenChangedAsync(bool open)
    {
        if (!open)
        {
            if (!await ConfirmDiscardIfDirtyAsync())
            {
                // SbDialog already closed itself; keep Open true and re-assert modality.
                await InvokeAsync(StateHasChanged);
                return;
            }

            ResetForm();
        }

        _dialogOpen = open;
    }

    private async Task<bool> ConfirmDiscardIfDirtyAsync()
    {
        if (!IsDirty)
        {
            return true;
        }

        return await Message.ConfirmAsync(L["KnowledgeBase:DiscardUnsavedChanges"]);
    }

    private void ResetForm()
    {
        _lengthError = null;
        _editingItemId = null;
        _editingDescendantIds = [];
        _parentId = string.Empty;
        _model = new CreateMenuItemDto
        {
            MenuId = _menu?.Id ?? Guid.Empty,
            Kind = MenuItemKind.Container,
            DisplayType = MenuItemDisplayType.Category,
            LinkTarget = MenuLinkTarget.SameTab,
            IsActive = true,
            IsVisible = true
        };
        CaptureBaseline();
    }

    private string? CategoryLengthError(string? displayName, string? slug)
    {
        var input = new KnowledgeBaseCategoryMenuItemInput
        {
            DisplayName = displayName?.Trim() ?? string.Empty,
            Slug = string.IsNullOrWhiteSpace(slug) ? null : slug.Trim()
        };
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true))
        {
            return null;
        }

        if (input.DisplayName.Length > KnowledgeBaseConsts.MaxCategoryNameLength)
        {
            return L["KnowledgeBase:CategoryNameTooLong", KnowledgeBaseConsts.MaxCategoryNameLength];
        }

        if ((input.Slug?.Length ?? 0) > KnowledgeBaseConsts.MaxCategorySlugLength)
        {
            return L["KnowledgeBase:CategorySlugTooLong", KnowledgeBaseConsts.MaxCategorySlugLength];
        }

        return null;
    }

    private void CaptureBaseline()
    {
        _baselineDisplayName = _model.DisplayName ?? string.Empty;
        _baselineSlug = _model.Slug ?? string.Empty;
        _baselineDescription = _model.Description;
        _baselineParentId = _parentId;
    }

    private int NextDisplayOrder(Guid? parentId)
    {
        var siblings = parentId.HasValue
            ? _flatItems.Where(x => x.ParentId == parentId).ToList()
            : _items;
        return siblings.Count == 0 ? 0 : siblings.Max(x => x.DisplayOrder) + 1;
    }

    private int GetParentDepth(string? parentIdText)
    {
        if (!Guid.TryParse(parentIdText, out var parentId))
        {
            return 0;
        }

        var depth = 1;
        var current = _flatItems.FirstOrDefault(x => x.Id == parentId);
        while (current?.ParentId != null)
        {
            depth++;
            current = _flatItems.FirstOrDefault(x => x.Id == current.ParentId.Value);
        }

        return depth;
    }

    private static HashSet<Guid> CollectDescendantIds(MenuItemTreeDto item)
    {
        var ids = new HashSet<Guid>();
        foreach (var child in item.Children)
        {
            ids.Add(child.Id);
            ids.UnionWith(CollectDescendantIds(child));
        }

        return ids;
    }

    private static IEnumerable<MenuItemTreeDto> Flatten(IEnumerable<MenuItemTreeDto> items)
    {
        foreach (var item in items)
        {
            yield return item;
            foreach (var child in Flatten(item.Children))
            {
                yield return child;
            }
        }
    }

    /// <summary>
    /// sufi-chain#418: items saved before the editor fix store the placeholder "_literalDisplayName".
    /// Edit shows the label the tree renders (or the item's own name) instead of the raw placeholder,
    /// so saving can't overwrite the real name with it.
    /// </summary>
    public static string ResolveEditableDisplayName(string? storedDisplayName, string? renderedLabel, string? name)
    {
        if (!string.IsNullOrWhiteSpace(storedDisplayName) && !BusinessTextEditorStorage.IsPlaceholder(storedDisplayName))
        {
            return storedDisplayName;
        }

        if (!string.IsNullOrWhiteSpace(renderedLabel) && !BusinessTextEditorStorage.IsPlaceholder(renderedLabel))
        {
            return renderedLabel.Trim();
        }

        if (!string.IsNullOrWhiteSpace(name)
            && !BusinessTextEditorStorage.IsPlaceholder(name)
            && !string.Equals(name, KnowledgeBaseConsts.CategoryMenuItemName, StringComparison.Ordinal))
        {
            return name.Trim();
        }

        return string.Empty;
    }

    private static string Slugify(string value)
    {
        return string.Join('-', value.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
