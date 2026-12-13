namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// One column on the source board, already resolved to its workflow status key.
/// </summary>
public readonly record struct TicketBoardColumnCopySource(
    string StatusKey,
    int SortOrder,
    int? WipLimit,
    TicketBoardWipMode WipMode = TicketBoardWipMode.Warn);

/// <summary>
/// Maps board columns onto another project's workflow by status key.
/// A key the target workflow does not have is left behind.
/// </summary>
public static class TicketBoardProjectCopy
{
    public static IReadOnlyList<TicketBoardColumnChange> MapColumns(
        IEnumerable<TicketBoardColumnCopySource> columns,
        IReadOnlyDictionary<string, Guid> targetStatusIdsByKey,
        Func<Guid> nextId)
    {
        var mapped = new List<TicketBoardColumnChange>();
        var seen = new HashSet<Guid>();
        foreach (var column in columns.OrderBy(item => item.SortOrder).ThenBy(item => item.StatusKey, StringComparer.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(column.StatusKey) ||
                !targetStatusIdsByKey.TryGetValue(column.StatusKey, out var statusId) ||
                !seen.Add(statusId))
            {
                continue;
            }

            mapped.Add(new TicketBoardColumnChange(nextId(), statusId, mapped.Count, column.WipLimit, column.WipMode));
        }

        return mapped;
    }
}
