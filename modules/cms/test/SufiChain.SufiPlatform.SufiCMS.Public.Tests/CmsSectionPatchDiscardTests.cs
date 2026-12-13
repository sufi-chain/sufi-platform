using System;
using System.Threading.Tasks;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsSectionPatchDiscardTests
{
    [Fact]
    public async Task Discard_clears_the_review_and_a_rejected_action_is_not_presented_again()
    {
        var session = new CmsStyleReviewSession();
        var actionId = Guid.NewGuid();
        session.Present(new CmsStyleReview
        {
            ActionId = actionId,
            IsPendingAction = true,
            Summary = "Section patch",
            AppliesToPage = true
        });

        Guid? rejected = null;
        await session.DiscardCurrentAsync(id =>
        {
            rejected = id;
            return Task.CompletedTask;
        });

        rejected.ShouldBe(actionId);
        session.Current.ShouldBeNull();
    }

    [Fact]
    public void A_rejected_section_patch_does_not_rebuild_the_overlay()
    {
        CmsSectionPatchReview.ShouldShow(CmsPendingActionStatus.Pending, hasHtml: true).ShouldBeTrue();
        CmsSectionPatchReview.ShouldShow(CmsPendingActionStatus.Rejected, hasHtml: true).ShouldBeFalse();
        CmsSectionPatchReview.ShouldShow(CmsPendingActionStatus.Pending, hasHtml: false).ShouldBeFalse();
    }
}
