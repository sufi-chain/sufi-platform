namespace SufiChain.SufiPlatform.UI.Navigation;

/// <summary>
/// A list of menu items with normalization support.
/// </summary>
public class ApplicationMenuItemList : List<ApplicationMenuItem>
{
    public ApplicationMenuItemList()
    {
    }

    public ApplicationMenuItemList(int capacity)
        : base(capacity)
    {
    }

    public ApplicationMenuItemList(IEnumerable<ApplicationMenuItem> collection)
        : base(collection)
    {
    }

    /// <summary>
    /// Normalizes this list and every child list: drop empty leaves, then sort by order.
    /// Dividers stay even when they have no URL.
    /// </summary>
    public void Normalize()
    {
        foreach (var item in this)
        {
            item.Items.Normalize();
        }

        RemoveEmptyItems();
        OrderItems();
    }

    private void RemoveEmptyItems()
    {
        RemoveAll(item => item.IsLeaf && string.IsNullOrEmpty(item.Url) && !item.IsDivider());
    }

    private void OrderItems()
    {
        var orderedItems = this.OrderBy(item => item.Order).ToArray();
        Clear();
        AddRange(orderedItems);
    }
}
