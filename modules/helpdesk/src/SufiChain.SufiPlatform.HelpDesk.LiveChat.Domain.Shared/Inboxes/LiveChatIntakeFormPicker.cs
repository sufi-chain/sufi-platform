namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

/// <summary>
/// Empty is allowed. A published id is allowed. An id already stored on the inbox stays
/// even when it is missing from the current published list, until the admin picks another.
/// </summary>
public static class LiveChatIntakeFormPicker
{
    public static bool IsAllowed(Guid? selected, Guid? current, IReadOnlyCollection<Guid> publishedIds)
    {
        if (selected is null || selected == Guid.Empty)
        {
            return true;
        }

        // IReadOnlyCollection: this assembly targets netstandard2.1, which has no IReadOnlySet.
        if (publishedIds is ISet<Guid> set)
        {
            if (set.Contains(selected.Value))
            {
                return true;
            }
        }
        else if (new HashSet<Guid>(publishedIds).Contains(selected.Value))
        {
            return true;
        }

        return current.HasValue && current.Value == selected.Value;
    }
}
