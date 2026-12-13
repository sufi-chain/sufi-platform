using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Permissions;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

public partial class CmsPublishReviewBar : CMSComponentBase
{
    private readonly List<CmsPendingActionDto> _items = new();
    private bool _busy;
    private bool _canReview;

    [Parameter]
    public Guid PageId { get; set; }

    [Parameter]
    public EventCallback OnReviewed { get; set; }

    [Inject]
    protected ICmsPendingActionAppService PendingActions { get; set; } = default!;

    protected override async Task OnParametersSetAsync()
    {
        _canReview = await IsGrantedAsync(CMSPermissions.Pages.Publish);
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        _items.Clear();
        if (!_canReview || PageId == Guid.Empty)
        {
            return;
        }

        var queue = await PendingActions.GetPublishQueueAsync(PageId);
        _items.AddRange(queue);
    }

    private Task ConfirmAsync(Guid id) => ResolveAsync(async () =>
    {
        await PendingActions.ConfirmAsync(id, new ConfirmCmsPendingActionDto());
        await Message.SuccessAsync(L["PendingAction:Published"].Value);
    });

    private Task RejectAsync(Guid id) => ResolveAsync(async () =>
    {
        await PendingActions.RejectAsync(id);
        await Message.InfoAsync(L["PendingAction:PublishRejected"].Value);
    });

    private async Task ResolveAsync(Func<Task> action)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        try
        {
            await action();
            await ReloadAsync();
            await OnReviewed.InvokeAsync();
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
