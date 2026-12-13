using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Public.Components;

public enum PublicGuidMultiLookupMode
{
    OrganizationUnit,
    Role
}

public partial class PublicGuidMultiLookupField : SufiFormsPublicComponentBase
{
    [Parameter] public string? Label { get; set; }
    [Parameter] public IReadOnlyCollection<Guid> SelectedIds { get; set; } = Array.Empty<Guid>();
    [Parameter] public EventCallback<IReadOnlyList<Guid>> SelectedIdsChanged { get; set; }
    [Parameter] public PublicGuidMultiLookupMode Mode { get; set; }

    private List<Guid> _ids = [];
    private Guid? _pendingId;

    protected override void OnParametersSet()
    {
        _ids = SelectedIds?.Distinct().ToList() ?? [];
    }

    private async Task OnPendingChangedAsync(Guid? id)
    {
        _pendingId = id;
        if (!id.HasValue || _ids.Contains(id.Value))
        {
            return;
        }

        _ids.Add(id.Value);
        _pendingId = null;
        await SelectedIdsChanged.InvokeAsync(_ids);
    }

    private async Task RemoveAsync(Guid id)
    {
        _ids.Remove(id);
        await SelectedIdsChanged.InvokeAsync(_ids);
    }
}
