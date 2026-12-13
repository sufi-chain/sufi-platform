using SufiChain.SufiPlatform.SufiCMS;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

public static class CmsSectionPatchReview
{
    public static bool ShouldShow(CmsPendingActionStatus status, bool hasHtml) =>
        status == CmsPendingActionStatus.Pending && hasHtml;
}
