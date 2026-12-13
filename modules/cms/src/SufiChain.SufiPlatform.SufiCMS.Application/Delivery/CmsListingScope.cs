namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public static class CmsListingScope
{
    public static (string? Name, bool CategoryOnly) Select(string? tag, string? category)
    {
        if (!string.IsNullOrWhiteSpace(category))
        {
            return (category.Trim(), true);
        }

        if (!string.IsNullOrWhiteSpace(tag))
        {
            return (tag.Trim(), false);
        }

        return (null, false);
    }
}
