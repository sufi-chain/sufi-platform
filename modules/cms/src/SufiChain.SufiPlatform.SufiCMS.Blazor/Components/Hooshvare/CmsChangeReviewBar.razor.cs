using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

public partial class CmsChangeReviewBar : CMSComponentBase
{
    [Microsoft.AspNetCore.Components.Inject] protected CmsStyleReviewSession Review { get; set; } = default!;
    [Microsoft.AspNetCore.Components.Inject] protected ICmsPendingActionAppService PendingActions { get; set; } = default!;

    private Task KeepAsync() => Review.Current?.KeepAsync?.Invoke() ?? Task.CompletedTask;

    private Task DiscardAsync() => Review.DiscardCurrentAsync(RejectPendingAsync);

    private async Task RejectPendingAsync(Guid id)
    {
        await PendingActions.RejectAsync(id);
    }

    private Task ChangeAsync() => Review.RequestChangeAsync();
}
