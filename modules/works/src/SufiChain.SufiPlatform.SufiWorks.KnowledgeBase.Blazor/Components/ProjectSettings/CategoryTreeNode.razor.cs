using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using SufiChain.SufiPlatform.Menus.Menus;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Components.ProjectSettings;

public partial class CategoryTreeNode
{
    [Parameter, EditorRequired]
    public MenuItemTreeDto Item { get; set; } = default!;

    [Parameter]
    public Guid? DraggingId { get; set; }

    [Parameter]
    public HashSet<Guid> ForbiddenDropIds { get; set; } = [];

    [Parameter]
    public EventCallback<MenuItemTreeDto> OnDragStart { get; set; }

    [Parameter]
    public EventCallback OnDragEnd { get; set; }

    [Parameter]
    public EventCallback<MenuDropRequest> OnDrop { get; set; }

    [Parameter]
    public EventCallback<Guid> OnAdd { get; set; }

    [Parameter]
    public EventCallback<MenuItemTreeDto> OnEdit { get; set; }

    [Parameter]
    public EventCallback<MenuItemTreeDto> OnMoveUp { get; set; }

    [Parameter]
    public EventCallback<MenuItemTreeDto> OnMoveDown { get; set; }

    [Parameter]
    public EventCallback<Guid> OnDelete { get; set; }

    private MenuDropPosition? _hoverPosition;

    private bool IsDragging => DraggingId == Item.Id;

    private bool IsForbidden => ForbiddenDropIds.Contains(Item.Id);

    private bool ShowDropZones => DraggingId.HasValue && !IsForbidden && !IsDragging;

    private Task StartDragAsync(DragEventArgs _) => OnDragStart.InvokeAsync(Item);

    private Task EndDragAsync(DragEventArgs _) => OnDragEnd.InvokeAsync();

    private Task AddChildAsync() => OnAdd.InvokeAsync(Item.Id);

    private Task EditAsync() => OnEdit.InvokeAsync(Item);

    private Task MoveUpAsync() => OnMoveUp.InvokeAsync(Item);

    private Task MoveDownAsync() => OnMoveDown.InvokeAsync(Item);

    private Task DeleteAsync() => OnDelete.InvokeAsync(Item.Id);

    private Task DropAsync(MenuDropPosition position)
    {
        if (!ShowDropZones)
        {
            return Task.CompletedTask;
        }

        _hoverPosition = null;
        return OnDrop.InvokeAsync(new MenuDropRequest
        {
            Target = Item,
            Position = position
        });
    }

    private void SetHover(MenuDropPosition position)
    {
        if (_hoverPosition != position)
        {
            _hoverPosition = position;
        }
    }

    private void ClearHover()
    {
        if (_hoverPosition != null)
        {
            _hoverPosition = null;
        }
    }
}
