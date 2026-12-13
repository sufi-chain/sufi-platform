namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public class TicketBoardCardFieldSpec
{
    public TicketBoardCardFieldSpec(string fieldKey, TicketBoardCardFieldSource source, int sortOrder, bool isVisible)
    {
        FieldKey = fieldKey;
        Source = source;
        SortOrder = sortOrder;
        IsVisible = isVisible;
    }

    public string FieldKey { get; }

    public TicketBoardCardFieldSource Source { get; }

    public int SortOrder { get; }

    public bool IsVisible { get; }
}
