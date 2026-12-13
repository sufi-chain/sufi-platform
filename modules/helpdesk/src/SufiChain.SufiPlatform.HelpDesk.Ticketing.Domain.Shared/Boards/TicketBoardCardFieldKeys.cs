namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Standard fields a board card can show. Custom field keys come from another module.
/// </summary>
public static class TicketBoardCardFieldKeys
{
    public const string Key = "key";
    public const string Title = "title";
    public const string TypeIcon = "typeIcon";
    public const string Priority = "priority";
    public const string Assignee = "assignee";
    public const string DueDate = "dueDate";
    public const string Labels = "labels";
    public const string Estimate = "estimate";
    public const string SlaTimer = "slaTimer";

    public static readonly string[] DefaultOrder =
    [
        Key,
        TypeIcon,
        Title,
        Priority,
        Assignee,
        DueDate,
        Labels,
        Estimate,
        SlaTimer
    ];

    public static bool IsStandard(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        for (var index = 0; index < DefaultOrder.Length; index++)
        {
            if (string.Equals(DefaultOrder[index], key, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public static string LocalizationKey(string fieldKey) => fieldKey switch
    {
        Key => "Ticketing:CardFieldKey",
        Title => "Ticketing:CardFieldTitle",
        TypeIcon => "Ticketing:CardFieldTypeIcon",
        Priority => "Ticketing:CardFieldPriority",
        Assignee => "Ticketing:CardFieldAssignee",
        DueDate => "Ticketing:CardFieldDueDate",
        Labels => "Ticketing:CardFieldLabels",
        Estimate => "Ticketing:CardFieldEstimate",
        SlaTimer => "Ticketing:CardFieldSla",
        _ => "Ticketing:CardLayoutCustomFields"
    };
}
