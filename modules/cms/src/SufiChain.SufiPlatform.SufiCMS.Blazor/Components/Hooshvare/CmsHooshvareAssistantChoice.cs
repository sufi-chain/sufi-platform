using SufiChain.SufiPlatform.SufiCMS;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

public static class CmsHooshvareAssistantChoice
{
    public static string Choose(bool isPost, DateTime? writerActivity, DateTime? siteBuilderActivity)
    {
        if (!isPost &&
            writerActivity.HasValue &&
            (!siteBuilderActivity.HasValue || writerActivity.Value > siteBuilderActivity.Value))
        {
            return SufiCMSHooshvareKeys.Writer;
        }

        return isPost
            ? SufiCMSHooshvareKeys.Writer
            : SufiCMSHooshvareKeys.SiteBuilder;
    }
}
